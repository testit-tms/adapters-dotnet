using System.Globalization;
using System.Net.Http;
using Microsoft.Extensions.Logging;
using Tms.Adapter.Core.Configurator;
using Tms.Adapter.Core.Client;
using Tms.Adapter.Core.Models;

namespace Tms.Adapter.Core.Writer;

public class Writer : IWriter
{
    private readonly ILogger<Writer> _logger;
    private readonly ITmsClient _client;
    private readonly TmsSettings _tmsSettings;

    public Writer(ILogger<Writer> logger, ITmsClient client, TmsSettings tmsSettings)
    {
        _logger = logger;
        _client = client;
        _tmsSettings = tmsSettings;
    }

    public async Task Write(TestContainer result, ClassContainer resultContainer)
    {
        _logger.LogDebug("Write autotest {@Autotest}", result);

        var externalId = result.ExternalId;
        if (string.IsNullOrWhiteSpace(externalId))
        {
            _logger.LogWarning("Skip write: externalId is empty");
            return;
        }

        const int maxAttempts = 3;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                try
                {
                    var autotest = await _client.IsAutotestExist(externalId);

                    if (autotest)
                    {
                        if (result.Status != Status.Failed)
                        {
                            await _client.UpdateAutotest(result, resultContainer).ConfigureAwait(false);
                        }
                        else
                        {
                            await _client.UpdateAutotest(result.ExternalId!, result.Links, result.ExternalKey!, result.Layer);
                        }
                    }
                    else
                    {
                        await _client.CreateAutotest(result, resultContainer).ConfigureAwait(false);
                    }

                    if (result.WorkItemIds.Count > 0)
                    {
                        await UpdateTestLinkToWorkItems(externalId, result.WorkItemIds).ConfigureAwait(false);
                    }
                }
                catch (Exception e) when (IsAlreadyExistsOrConflict(e))
                {
                    // TMS 6.0 / concurrent update: do not block sendTestResults.
                    _logger.LogWarning(e, "Autotest metadata update failed with conflict for {ID}; still submitting result",
                        externalId);
                }

                await _client.SubmitTestCaseResult(result, resultContainer).ConfigureAwait(false);

                _logger.LogDebug("Autotest with ID {ID} successfully written", result.ExternalId);
                return;
            }
            catch (Exception e) when (attempt < maxAttempts && IsTransient(e))
            {
                _logger.LogWarning(e, "Transient write failure for {ID}, retry {Attempt}/{Max}",
                    externalId, attempt, maxAttempts);
                await Task.Delay(500 * attempt).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Can not write autotest with ID {ID}", externalId);
                return;
            }
        }
    }

    private static bool IsTransient(Exception ex)
    {
        for (var current = ex; current != null; current = current.InnerException)
        {
            if (current is HttpRequestException or IOException)
            {
                return true;
            }

            var message = current.Message ?? string.Empty;
            if (message.Contains("connection reset", StringComparison.OrdinalIgnoreCase)
                || message.Contains("SSL connection could not be established", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAlreadyExistsOrConflict(Exception ex)
    {
        for (var current = ex; current != null; current = current.InnerException)
        {
            var message = current.Message ?? string.Empty;
            if (message.Contains("AlreadyExists", StringComparison.OrdinalIgnoreCase)
                || message.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                || message.Contains("HTTP 409", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (current.GetType().Name.Contains("AlreadyExists", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private async Task UpdateTestLinkToWorkItems(string externalId, List<string> workItemIds)
    {
        var autotest = await _client.GetAutotestByExternalId(externalId);

        if (autotest == null)
        {
            _logger.LogError("Autotest with {ID} not found", externalId);
            return;
        }

        var autotestId = autotest.Id.ToString();

        var linkedWorkItems = await _client.GetWorkItemsLinkedToAutoTest(autotestId).ConfigureAwait(false);

        foreach (var linkedWorkItem in linkedWorkItems)
        {
            var linkedWorkItemId = linkedWorkItem.GlobalId.ToString(CultureInfo.InvariantCulture);

            if (workItemIds.Remove(linkedWorkItemId))
            {
                continue;
            }

            if (_tmsSettings.AutomaticUpdationLinksToTestCases)
            {
                await _client.DeleteAutoTestLinkFromWorkItem(autotestId, linkedWorkItemId).ConfigureAwait(false);
            }
        }

        await _client.LinkAutoTestToWorkItems(autotestId, workItemIds).ConfigureAwait(false);
    }
}