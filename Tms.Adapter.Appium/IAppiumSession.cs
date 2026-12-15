namespace Tms.Adapter.Appium;

/// <summary>
/// Abstraction over an Appium / WebDriver session for artifact capture.
/// Implement with your AppiumDriver or wrap OpenQA.Selenium.IWebDriver.
/// </summary>
public interface IAppiumSession
{
    byte[]? GetScreenshotPng();
    string? GetPageSource();
    string? GetLogs(string logType);
}
