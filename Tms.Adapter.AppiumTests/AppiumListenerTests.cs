using Tms.Adapter.Appium;

namespace Tms.Adapter.AppiumTests;

[TestClass]
public class AppiumListenerTests
{
    [TestCleanup]
    public void Cleanup() => AppiumDriverHolder.Clear();

    [TestMethod]
    public void FluentTogglesAreApplied()
    {
        var listener = new AppiumListener()
            .SaveScreenshots(true)
            .SavePageSource(true)
            .IncludeAppiumSteps(true)
            .SaveLogs("driver");

        Assert.IsTrue(listener.SaveScreenshotsEnabled);
        Assert.IsTrue(listener.SavePageSourceEnabled);
        Assert.IsTrue(listener.IncludeAppiumStepsEnabled);
        CollectionAssert.AreEqual(new[] { "driver" }, listener.LogTypes.ToArray());
    }

    [TestMethod]
    public void SetDriverStoresInHolder()
    {
        var session = new FakeSession();
        new AppiumListener().SetDriver(session);
        Assert.AreSame(session, AppiumDriverHolder.GetDriver());
    }

    [TestMethod]
    public void BeforeCommandIsNoOpWhenStepsDisabled()
    {
        var listener = new AppiumListener().IncludeAppiumSteps(false);
        listener.BeforeCommand("tap");
        listener.AfterCommand(true);
    }

    private sealed class FakeSession : IAppiumSession
    {
        public byte[]? GetScreenshotPng() => null;
        public string? GetPageSource() => null;
        public string? GetLogs(string logType) => null;
    }
}
