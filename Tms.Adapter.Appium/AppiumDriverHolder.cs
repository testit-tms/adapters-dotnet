namespace Tms.Adapter.Appium;

public static class AppiumDriverHolder
{
    private static readonly AsyncLocal<IAppiumSession?> Driver = new();

    public static void SetDriver(IAppiumSession? driver) => Driver.Value = driver;

    public static IAppiumSession? GetDriver() => Driver.Value;

    public static void Clear() => Driver.Value = null;
}
