using System.Text;
using Tms.Adapter.Appium;

namespace Tms.Adapter.AppiumTests;

[TestClass]
public class AppiumArtifactsTests
{
    private sealed class FakeSession : IAppiumSession
    {
        public byte[]? Screenshot { get; set; } = [1, 2, 3];
        public string? PageSource { get; set; } = "<hierarchy/>";
        public string? Logs { get; set; } = "info hello";

        public byte[]? GetScreenshotPng() => Screenshot;
        public string? GetPageSource() => PageSource;
        public string? GetLogs(string logType) => Logs;
    }

    [TestMethod]
    public void SaveScreenshotWritesFile()
    {
        var path = AppiumArtifacts.SaveScreenshot(new FakeSession());
        Assert.IsNotNull(path);
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, File.ReadAllBytes(path!));
    }

    [TestMethod]
    public void SavePageSourceWritesXml()
    {
        var path = AppiumArtifacts.SavePageSource(new FakeSession());
        Assert.IsNotNull(path);
        Assert.AreEqual("<hierarchy/>", File.ReadAllText(path!, Encoding.UTF8));
    }

    [TestMethod]
    public void SaveLogsWritesContent()
    {
        var path = AppiumArtifacts.SaveLogs(new FakeSession(), "driver");
        Assert.IsNotNull(path);
        StringAssert.Contains(File.ReadAllText(path!), "hello");
    }

    [TestMethod]
    public void HelpersReturnNullWithoutSession()
    {
        Assert.IsNull(AppiumArtifacts.SaveScreenshot(null));
        Assert.IsNull(AppiumArtifacts.SavePageSource(null));
        Assert.IsNull(AppiumArtifacts.SaveLogs(null, "driver"));
    }
}
