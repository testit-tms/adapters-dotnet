using Tms.Adapter.Core.Models;
using Tms.Adapter.Core.Service;
using Tms.Adapter.Core.Utils;

namespace Tms.Adapter.CoreTests.Service;

[TestClass]
public class AdapterManagerLifecycleTests
{
    [TestInitialize]
    public void InitializeTest()
    {
        AdapterManager.ClearInstance();
        Environment.SetEnvironmentVariable("TMS_DISABLE_NETWORK", "true");
        Environment.SetEnvironmentVariable("TMS_URL", "https://example.com");
        Environment.SetEnvironmentVariable("TMS_PRIVATE_TOKEN", "token");
        Environment.SetEnvironmentVariable("TMS_PROJECT_ID", Guid.NewGuid().ToString());
        Environment.SetEnvironmentVariable("TMS_CONFIGURATION_ID", Guid.NewGuid().ToString());
        Environment.SetEnvironmentVariable("TMS_TEST_RUN_ID", Guid.NewGuid().ToString());
        Environment.SetEnvironmentVariable("TMS_IMPORT_REALTIME", "false");
    }

    [TestCleanup]
    public void CleanupTest()
    {
        AdapterManager.ClearInstance();
        Environment.SetEnvironmentVariable("TMS_DISABLE_NETWORK", null);
        Environment.SetEnvironmentVariable("TMS_IMPORT_REALTIME", null);
    }

    [TestMethod]
    public void StartStopWrite_TestContainerAndTestCase_Succeeds()
    {
        var adapter = AdapterManager.Instance;
        var parent = new ClassContainer { Id = Hash.NewId() };
        var child = new ClassContainer { Id = Hash.NewId() };
        var test = new TestContainer
        {
            Id = Hash.NewId(),
            ExternalId = "lifecycle-case",
            Status = Status.Passed
        };

        adapter.StartTestContainer(parent);
        adapter.StartTestContainer(parent.Id, child);
        adapter.StartTestCase(child.Id, test);
        adapter.UpdateTestCase(t => t.Title = "updated-title");
        adapter.StopTestCase(t => t.Status = Status.Passed);
        adapter.StopTestContainer(child.Id);
        adapter.WriteTestCase(test.Id, child.Id);

        Assert.AreEqual("updated-title", test.Title);
        Assert.AreEqual(Stage.Finished, test.Stage);
        Assert.AreNotEqual(0, test.Stop);
        Assert.AreEqual(child.Id, parent.Children.Single());
        Assert.AreEqual(test.Id, child.Children.Single());
    }

    [TestMethod]
    public void WriteTestCase_UnknownIds_SkipsWithoutThrow()
    {
        var adapter = AdapterManager.Instance;

        adapter.WriteTestCase(Hash.NewId(), Hash.NewId());
    }

    [TestMethod]
    public void FixtureLifecycle_BeforeAndAfter_Succeeds()
    {
        var adapter = AdapterManager.Instance;
        var container = new ClassContainer { Id = Hash.NewId() };
        var before = new FixtureResult { DisplayName = "before" };
        var after = new FixtureResult { DisplayName = "after" };
        var beforeId = Hash.NewId();
        var afterId = Hash.NewId();

        adapter.StartTestContainer(container);
        adapter.StartBeforeFixture(container.Id, beforeId, before);
        adapter.UpdateFixture(f => f.Status = Status.Passed);
        adapter.StopFixture(f => f.Description = "before-done");

        adapter.StartAfterFixture(container.Id, afterId, after);
        adapter.UpdateFixture(afterId, f => f.Status = Status.Passed);
        adapter.StopFixture(afterId);

        Assert.AreEqual(1, container.Befores.Count);
        Assert.AreEqual(1, container.Afters.Count);
        Assert.AreEqual(Stage.Finished, before.Stage);
        Assert.AreEqual(Stage.Finished, after.Stage);
        Assert.AreEqual("before-done", before.Description);
        Assert.AreNotEqual(0, before.Stop);
        Assert.AreNotEqual(0, after.Stop);
    }

    [TestMethod]
    public void StepLifecycle_StartUpdateStop_Succeeds()
    {
        var adapter = AdapterManager.Instance;
        var container = new ClassContainer { Id = Hash.NewId() };
        var test = new TestContainer
        {
            Id = Hash.NewId(),
            ExternalId = "step-case",
            Status = Status.Passed
        };
        var step = new StepResult { DisplayName = "step-1" };
        var stepId = Hash.NewId();

        adapter.StartTestContainer(container);
        adapter.StartTestCase(container.Id, test);
        adapter.StartStep(test.Id, stepId, step);
        adapter.UpdateStep(s => s.Description = "running");
        adapter.StopStep(s => s.Status = Status.Passed);

        Assert.AreEqual(1, test.Steps.Count);
        Assert.AreSame(step, test.Steps[0]);
        Assert.AreEqual(Stage.Finished, step.Stage);
        Assert.AreEqual(Status.Passed, step.Status);
        Assert.AreEqual("running", step.Description);
        Assert.AreNotEqual(0, step.Stop);
    }

    [TestMethod]
    public void AddMessageAndLinks_AppliedOnStopTestCase()
    {
        var adapter = AdapterManager.Instance;
        var container = new ClassContainer { Id = Hash.NewId() };
        var test = new TestContainer
        {
            Id = Hash.NewId(),
            ExternalId = "msg-links-case",
            Status = Status.Passed
        };
        var link = new Link("https://example.com/wi", "title", "desc", LinkType.Issue);

        adapter.StartTestContainer(container);
        adapter.StartTestCase(container.Id, test);
        adapter.AddMessage("hello from adapter");
        adapter.AddLinks([link]);
        adapter.StopTestCase(test.Id);

        Assert.AreEqual("hello from adapter", test.Message);
        Assert.AreEqual(1, test.ResultLinks.Count);
        Assert.AreEqual(link.Url, test.ResultLinks[0].Url);
    }

    [TestMethod]
    public void AddMessage_WhenFailed_DoesNotOverwriteMessage()
    {
        var adapter = AdapterManager.Instance;
        var container = new ClassContainer { Id = Hash.NewId() };
        var test = new TestContainer
        {
            Id = Hash.NewId(),
            ExternalId = "failed-msg-case",
            Status = Status.Failed,
            Message = "original failure"
        };

        adapter.StartTestContainer(container);
        adapter.StartTestCase(container.Id, test);
        adapter.AddMessage("should-not-apply");
        adapter.StopTestCase(test.Id);

        Assert.AreEqual("original failure", test.Message);
    }

    [TestMethod]
    public void OnRunningStarted_AndOnBlockCompleted_WhenSyncStorageNull_DoNotThrow()
    {
        var adapter = AdapterManager.Instance;

        adapter.OnRunningStarted();
        adapter.OnBlockCompleted();
    }

    [TestMethod]
    public void Dispose_AndClearInstance_DoNotThrow()
    {
        var adapter = AdapterManager.Instance;
        adapter.Dispose();
        AdapterManager.ClearInstance();

        Assert.AreNotSame(adapter, AdapterManager.Instance);
    }
}
