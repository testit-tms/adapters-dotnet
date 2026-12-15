using Tms.Adapter.Core.Models;
using Tms.Adapter.Core.Service;

namespace Tms.Adapter.Appium;

/// <summary>
/// Companion listener for Appium sessions. Lifecycle stays in MSTest/NUnit/XUnit adapters;
/// this class attaches screenshots / page source / logs and optional UI steps.
/// </summary>
public class AppiumListener
{
    private IAppiumSession? _driver;
    private bool _saveScreenshots;
    private bool _savePageSource;
    private bool _includeAppiumSteps;
    private readonly List<string> _logTypes = new();

    public AppiumListener SetDriver(IAppiumSession driver)
    {
        _driver = driver;
        AppiumDriverHolder.SetDriver(driver);
        return this;
    }

    public AppiumListener SaveScreenshots(bool enabled = true)
    {
        _saveScreenshots = enabled;
        return this;
    }

    public AppiumListener SavePageSource(bool enabled = true)
    {
        _savePageSource = enabled;
        return this;
    }

    public AppiumListener IncludeAppiumSteps(bool enabled = true)
    {
        _includeAppiumSteps = enabled;
        return this;
    }

    public AppiumListener SaveLogs(string logType)
    {
        _logTypes.Add(logType);
        return this;
    }

    public bool SaveScreenshotsEnabled => _saveScreenshots;
    public bool SavePageSourceEnabled => _savePageSource;
    public bool IncludeAppiumStepsEnabled => _includeAppiumSteps;
    public IReadOnlyList<string> LogTypes => _logTypes;

    public void OnFail()
    {
        var driver = _driver ?? AppiumDriverHolder.GetDriver();
        if (driver == null)
        {
            return;
        }

        var directory = Path.Combine(Path.GetTempPath(), "testit-appium-" + Guid.NewGuid().ToString("N"));
        var paths = new List<string>();

        if (_saveScreenshots)
        {
            var path = AppiumArtifacts.SaveScreenshot(driver, directory);
            if (path != null) paths.Add(path);
        }

        if (_savePageSource)
        {
            var path = AppiumArtifacts.SavePageSource(driver, directory);
            if (path != null) paths.Add(path);
        }

        foreach (var logType in _logTypes)
        {
            var path = AppiumArtifacts.SaveLogs(driver, logType, directory);
            if (path != null) paths.Add(path);
        }

        if (paths.Count > 0)
        {
            Core.Service.Adapter.AddAttachments(paths);
        }
    }

    public void BeforeCommand(string title)
    {
        if (!_includeAppiumSteps)
        {
            return;
        }

        AdapterManager.Instance.StartStep(new StepResult { DisplayName = title });
    }

    public void AfterCommand(bool passed)
    {
        if (!_includeAppiumSteps)
        {
            return;
        }

        AdapterManager.Instance.StopStep(step =>
        {
            step.Status = passed ? Status.Passed : Status.Failed;
        });
    }
}
