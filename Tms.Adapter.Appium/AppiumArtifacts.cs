using System.Text;

namespace Tms.Adapter.Appium;

public static class AppiumArtifacts
{
    public static string? SaveScreenshot(IAppiumSession? session, string? directory = null)
    {
        if (session == null)
        {
            return null;
        }

        try
        {
            var bytes = session.GetScreenshotPng();
            if (bytes == null || bytes.Length == 0)
            {
                return null;
            }

            var dir = directory ?? Path.Combine(Path.GetTempPath(), "testit-appium-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "screenshot.png");
            File.WriteAllBytes(path, bytes);
            return path;
        }
        catch
        {
            return null;
        }
    }

    public static string? SavePageSource(IAppiumSession? session, string? directory = null)
    {
        if (session == null)
        {
            return null;
        }

        try
        {
            var source = session.GetPageSource();
            if (string.IsNullOrEmpty(source))
            {
                return null;
            }

            var dir = directory ?? Path.Combine(Path.GetTempPath(), "testit-appium-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "page_source.xml");
            File.WriteAllText(path, source, Encoding.UTF8);
            return path;
        }
        catch
        {
            return null;
        }
    }

    public static string? SaveLogs(IAppiumSession? session, string logType, string? directory = null)
    {
        if (session == null || string.IsNullOrWhiteSpace(logType))
        {
            return null;
        }

        try
        {
            var content = session.GetLogs(logType);
            if (string.IsNullOrEmpty(content))
            {
                return null;
            }

            var dir = directory ?? Path.Combine(Path.GetTempPath(), "testit-appium-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, $"logs-{logType}.txt");
            File.WriteAllText(path, content, Encoding.UTF8);
            return path;
        }
        catch
        {
            return null;
        }
    }
}
