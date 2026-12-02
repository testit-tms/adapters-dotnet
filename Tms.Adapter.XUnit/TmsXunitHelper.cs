using Tms.Adapter.Core.Attributes;
using Tms.Adapter.Core.Models;
using Tms.Adapter.Core.Service;
using Tms.Adapter.Core.Utils;
using Xunit.Abstractions;

namespace Tms.Adapter.XUnit;

public static class TmsXunitHelper
{
    private static int _initialized;
    private static int _runStarted;

    /// <summary>
    /// Ensure SyncStorage worker status is set on first test and cleanup is registered.
    /// </summary>
    private static void EnsureInitialized()
    {
        if (Interlocked.CompareExchange(ref _initialized, 1, 0) == 0)
        {
            AppDomain.CurrentDomain.ProcessExit += (_, _) =>
            {
                AdapterManager.Instance.OnBlockCompleted();
            };
        }
    }

    /// <summary>
    /// xUnit sends assembly lifecycle messages to IMessageSink, not the per-test-case IMessageBus.
    /// Start the worker on the first test when assembly hooks are unavailable.
    /// </summary>
    private static void EnsureRunStarted()
    {
        EnsureInitialized();

        if (Interlocked.CompareExchange(ref _runStarted, 1, 0) == 0)
        {
            AdapterManager.Instance.OnRunningStarted();
        }
    }

    public static void OnRunStarted()
    {
        EnsureInitialized();
        Interlocked.Exchange(ref _runStarted, 1);
        AdapterManager.Instance.OnRunningStarted();
    }

    public static void OnRunFinished()
    {
        EnsureInitialized();
        AdapterManager.Instance.OnBlockCompleted();
    }

    public static void OnTestCaseStarted()
    {
        EnsureRunStarted();
    }

    public static void StartTestContainer(ITestCaseStarting testCaseStarting)
    {
        EnsureRunStarted();

        if (testCaseStarting.TestCase is not ITmsAccessor testResults)
        {
            return;
        }

        StartTestContainer(testResults);
    }

    public static void StartTestCase(ITestCaseMessage testCaseMessage)
    {
        if (testCaseMessage.TestCase is not ITmsAccessor testResults)
        {
            return;
        }

        var testCase = testCaseMessage.TestCase;
        var nameSpace = GetNameSpace(testCase.TestMethod.TestClass.Class.Name);
        var className = GetClassName(testCase.TestMethod.TestClass.Class.Name);
        var externalKey =
            $"{testCase.TestMethod.TestClass.Class.Name}.{testCase.TestMethod.Method.Name}";
        testResults.TestResult = new TestContainer
        {
            Id = Hash.NewId(),
            ClassName = className,
            Namespace = nameSpace,
            Parameters = testCase.TestMethod.Method.GetParameters()
                .Zip(testCase.TestMethodArguments ?? Array.Empty<object>(), (parameter, value) => new
                {
                    parameter,
                    value
                })
                .ToDictionary(x => x.parameter.Name, x => x.value.ToString()),
            ExternalKey = externalKey,
        };
        UpdateTestDataFromAttributes(testResults.TestResult, testCase);
        AdapterManager.Instance.StartTestCase(testResults.ClassContainer!.Id, testResults.TestResult);
    }

    public static void MarkTestCaseAsFailed(ITestFailed testFailed)
    {
        if (testFailed.TestCase is not ITmsAccessor testResults)
        {
            return;
        }

        testResults.TestResult!.Message = string.Join('\n', testFailed.Messages);
        testResults.TestResult.Trace = string.Join('\n', testFailed.StackTraces);
        testResults.TestResult.Status = Status.Failed;
    }

    public static void MarkTestCaseAsPassed(ITestPassed testPassed)
    {
        if (testPassed.TestCase is not ITmsAccessor testResults)
        {
            return;
        }

        testResults.TestResult!.Status = Status.Passed;
    }

    public static void MarkTestCaseAsSkipped(ITestCaseMessage testCaseMessage)
    {
        if (testCaseMessage.TestCase is not ITmsAccessor testResults)
        {
            return;
        }

        testResults.TestResult!.Message = testCaseMessage.TestCase.SkipReason;
        testResults.TestResult.Status = Status.Skipped;
    }

    public static void FinishTestCase(ITestCaseMessage testCaseMessage)
    {
        if (testCaseMessage.TestCase is not ITmsAccessor testResults)
        {
            return;
        }

        AdapterManager.Instance.StopTestCase(testResults.TestResult!.Id);
        AdapterManager.Instance.StopTestContainer(testResults.ClassContainer!.Id);
        AdapterManager.Instance.WriteTestCase(testResults.TestResult.Id, testResults.ClassContainer.Id);

        // importRealtime=false buffers results; ITestAssemblyFinished is not delivered to TmsMessageBus.
        AdapterManager.Instance.FlushBufferedTestCases();
    }

    private static void StartTestContainer(ITmsAccessor testResult)
    {
        var uuid = Hash.NewId();
        testResult.ClassContainer = new ClassContainer
        {
            Id = uuid
        };
        AdapterManager.Instance.StartTestContainer(testResult.ClassContainer);
    }

    private static void UpdateTestDataFromAttributes(TestContainer testResult, ITestCase testCase)
    {
        var methodAttributes = testCase.TestMethod.Method.GetCustomAttributes(typeof(ITmsAttribute));

        foreach (var attribute in methodAttributes)
        {
            switch (((IReflectionAttributeInfo)attribute).Attribute)
            {
                case DescriptionAttribute description:
                    testResult.Description = ReplaceParameters(description.Value, testResult.Parameters!);
                    break;

                case DisplayNameAttribute displayName:
                    testResult.DisplayName = ReplaceParameters(displayName.Value, testResult.Parameters!);
                    break;

                case ExternalIdAttribute externalId:
                    testResult.ExternalId = ReplaceParameters(externalId.Value, testResult.Parameters!);
                    break;

                case LabelsAttribute labels:
                    testResult.Labels = labels.Lables;
                    break;
                
                case TagsAttribute tags:
                    testResult.Tags = tags.Tags;
                    break;

                case TitleAttribute title:
                    testResult.Title = ReplaceParameters(title.Value, testResult.Parameters!);
                    break;

                case WorkItemIdAttribute workItemId:
                    testResult.WorkItemIds = [ReplaceParameters(workItemId.Value, testResult.Parameters!)];
                    break;

                case WorkItemIdsAttribute workItemIds:
                    Console.WriteLine("WorkItemIds is deprecated. Use WorkItemId with a single globalId instead.");
                    if (testResult.WorkItemIds.Count == 0)
                    {
                        testResult.WorkItemIds = workItemIds.Ids;
                    }
                    break;

                case LinksAttribute links:
                    testResult.Links.Add(links.Link);
                    break;

                case LayerAttribute layer:
                    testResult.Layer = ReplaceParameters(layer.Value, testResult.Parameters!);
                    break;
            }
        }

        if (string.IsNullOrEmpty(testResult.DisplayName))
        {
            testResult.DisplayName = testCase.DisplayName.Split('.')[^1];
        }

        if (string.IsNullOrEmpty(testResult.ExternalId))
        {
            testResult.ExternalId =
                Hash.GetStringSha256Hash(testResult.Namespace + "." + testResult.ClassName + "." + testResult.DisplayName);
        }
    }

    private static string GetClassName(string value)
    {
        var items = value.Split('.');

        return items[^1];
    }

    private static string GetNameSpace(string value)
    {
        var items = value.Split('.');

        return string.Join('.', items.Take(items.Length - 1));
    }

    private static string? ReplaceParameters(string? value, Dictionary<string, string?>? parameters)
    {
        if (string.IsNullOrEmpty(value) || parameters is null) return value;

        foreach (var pair in parameters)
        {
            var key = $"{{{pair.Key}}}";
            value = value.Replace(key, pair.Value);
        }

        return value;
    }
}