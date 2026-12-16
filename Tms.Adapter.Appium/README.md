# Test IT TMS Adapter for Appium

![Test IT](https://raw.githubusercontent.com/testit-tms/adapters-dotnet/main/images/banner.png)

Companion adapter for Appium / WebDriver sessions. Use it **together** with a
framework adapter and `TestIT.Adapter.Core`. Lifecycle, adapter modes, sync-storage
and metadata stay in the framework adapter; this package attaches session artifacts
and optional UI steps.

Cross-language contract: [docs/appium-companion-contract.md](../docs/appium-companion-contract.md).

## Supported runners

| Runner (framework adapter) | Support |
|----------------------------|---------|
| XUnit (`TestIT.Adapter.XUnit`) | `AppiumListener` + `IAppiumSession`; call `OnFail()` on failure |
| NUnit (`TestIT.Adapter.NUnit`) | Same listener API; lifecycle in the NUnit adapter |
| MSTest (`TestIT.Adapter.MSTest`) | Same listener API |
| SpecFlow (`TestIT.Adapter.SpecFlowPlugin`) | Same listener API |

The companion is **not** locked to one runner. Attributes and TMS upload stay in the framework adapter.

## Getting Started

### Installation

#### NuGet CLI

```bash
Install-Package TestIT.Adapter.Appium
Install-Package TestIT.Adapter.XUnit
Install-Package TestIT.Adapter.Core
```

#### .NET CLI

```bash
dotnet package add TestIT.Adapter.Appium
dotnet package add TestIT.Adapter.XUnit
dotnet package add TestIT.Adapter.Core
```

Also reference your Appium .NET client and wrap the driver with `IAppiumSession`.

## Usage

### Configuration

Settings are applied through the framework adapter / `TestIT.Adapter.Core` (same `Tms.config.json` as XUnit).

| Description                                                                                                                                                                                                                                                                                                         | File property                     | Environment variable                       |
|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------|--------------------------------------------|
| Location of the TMS instance                                                                                                                                                                                                                                                                                        | url                               | TMS_URL                                    |
| API secret key [How to getting API secret key?](https://github.com/testit-tms/.github/tree/main/configuration#privatetoken)                                                                                                                                                                                         | privateToken                      | TMS_PRIVATE_TOKEN                          | 
| ID of project in TMS instance [How to getting project ID?](https://github.com/testit-tms/.github/tree/main/configuration#projectid)                                                                                                                                                                                 | projectId                         | TMS_PROJECT_ID                             | 
| ID of configuration in TMS instance [How to getting configuration ID?](https://github.com/testit-tms/.github/tree/main/configuration#configurationid)                                                                                                                                                               | configurationId                   | TMS_CONFIGURATION_ID                       | 
| ID of the created test run in TMS instance. If you don't provide a test run ID, the adapter will automatically create one.                                                                                                                                                                                          | testRunId                         | TMS_TEST_RUN_ID                            | 
| Tags of the test run (**It's optional**). Comma-separated list or JSON array                                                                                                                                                                                                                                        | testRunTags                       | TMS_TEST_RUN_TAGS                          |
| Links of the test run (**It's optional**). JSON array (`url` required; `title`/`description`/`type` optional). Types: Related, BlockedBy, Defect, Issue, Requirement, Repository                                                                                                                                   | testRunLinks                      | TMS_TEST_RUN_LINKS                         |
| It enables/disables certificate validation (**It's optional**). Default value - true                                                                                                                                                                                                                                | certValidation                    | TMS_CERT_VALIDATION                        | 
| Mode of automatic creation test cases (**It's optional**). Default value - false. The adapter supports following modes:<br/>true - in this mode, the adapter will create a test case linked to the created autotest (not to the updated autotest)<br/>false - in this mode, the adapter will not create a test case | automaticCreationTestCases        | TMS_AUTOMATIC_CREATION_TEST_CASES          |
| Mode of automatic updation links to test cases (**It's optional**). Default value - false. The adapter supports following modes:<br/>true - in this mode, the adapter will update links to test cases<br/>false - in this mode, the adapter will not update link to test cases                                      | automaticUpdationLinksToTestCases | TMS_AUTOMATIC_UPDATION_LINKS_TO_TEST_CASES |
| Enable debug logs (**It's optional**). Default value - false                                                                                                                                                                                                                                                        | isDebug                           | -                                          |
| Mode of import type selection when launching autotests (**It's optional**). Default value - true. true — publish each result when ready; false — buffer and publish at end of the run (first result is still InProgress via Sync Storage)                                                                       | importRealtime                    | TMS_IMPORT_REALTIME                        |
| Sync Storage local port (**It's optional**, 49152 by default)                                                                                                                                                                                                                                                       | syncStoragePort                   | TMS_SYNC_STORAGE_PORT                      |

#### File

Create **Tms.config.json** file in the project directory:

```json
{
  "url": "URL",
  "privateToken": "USER_PRIVATE_TOKEN",
  "projectId": "PROJECT_ID",
  "configurationId": "CONFIGURATION_ID",
  "testRunId": "TEST_RUN_ID",
  "testRunTags": ["smoke", "nightly"],
  "testRunLinks": [{"url": "https://gitlab.example.com/group/project/-/jobs/12345", "title": "CI Job", "type": "Related"}],
  "automaticCreationTestCases": false,
  "automaticUpdationLinksToTestCases": false,
  "certValidation": true,
  "isDebug": true,
  "importRealtime": true,
  "syncStoragePort": 49152
}
```

### How to run

If you specified TestRunId, then just run the command:

```bash
dotnet test
```

To create and complete TestRun you can use the [Test IT CLI](https://docs.testit.software/user-guide/integrations/cli.html):

```bash
$ export TMS_TOKEN=<YOUR_TOKEN>
$ testit \
  testrun create
  --url https://tms.testit.software \
  --project-id 5236eb3f-7c05-46f9-a609-dc0278896464 \
  --testrun-name "New test run" \
  --output tmp/output.txt

$ export TMS_TEST_RUN_ID=$(cat output.txt)  

$ dotnet test

$ testit testrun complete
  --url https://tms.testit.software \
  --testrun-id $(cat tmp/output.txt)
```

### Run with filter
To create filter by autotests you can use the Test IT CLI (use adapterMode 1 for run with filter):

```
$ export TMS_TOKEN=<YOUR_TOKEN>
$ testit autotests_filter 
  --url https://tms.testit.software \
  --configuration-id 5236eb3f-7c05-46f9-a609-dc0278896464 \
  --testrun-id 6d4ac4b7-dd67-4805-b879-18da0b89d4a8 \
  --framework xunit \
  --output tmp/filter.txt

$ export TMS_TEST_RUN_ID=6d4ac4b7-dd67-4805-b879-18da0b89d4a8
$ export TMS_ADAPTER_MODE=1

$ dotnet test --filter "$(cat tmp/filter.txt)"
```

### AppiumListener

```csharp
using Tms.Adapter.Appium;

var listener = new AppiumListener()
    .SaveScreenshots(true)
    .SavePageSource(true)
    .SaveLogs("driver")
    .IncludeAppiumSteps(false)
    .SetDriver(session); // IAppiumSession

try
{
    // Appium interactions
}
catch
{
    listener.OnFail();
    throw;
}
```

| Method | Description |
|--------|-------------|
| `SaveScreenshots(true)` | Attach PNG screenshot on `OnFail()` |
| `SavePageSource(true)` | Attach page / XML source on `OnFail()` |
| `SaveLogs("driver")` | Attach logs on `OnFail()` |
| `IncludeAppiumSteps(true)` | Enable `BeforeCommand` / `AfterCommand` UI steps |
| `SetDriver(session)` | Bind session (also stored in `AppiumDriverHolder`) |
| `OnFail()` | Attach configured artifacts |

### Appium UI steps

`IncludeAppiumSteps(true)` only **allows** UI steps. There is no automatic interception of
driver commands: call `BeforeCommand(title)` / `AfterCommand(passed)` around an interaction.

### Framework steps (runner adapter)

You can also create steps via the framework adapter (for example `[Step]` on xUnit). This companion
does not replace them — both can be used together.

See [Tms.Adapter.XUnit — `[Step]`](https://github.com/testit-tms/adapters-dotnet/tree/main/Tms.Adapter.XUnit#usage).

### Attributes

Use attributes from the framework adapter (`ExternalId`, `WorkItemId`, `Step`, …).

See [Tms.Adapter.XUnit — Attributes](https://github.com/testit-tms/adapters-dotnet/tree/main/Tms.Adapter.XUnit#attributes).

### IAppiumSession

Implement the interface for your Appium driver, for example:

```csharp
public sealed class SeleniumAppiumSession : IAppiumSession
{
    private readonly OpenQA.Selenium.IWebDriver _driver;

    public SeleniumAppiumSession(OpenQA.Selenium.IWebDriver driver) => _driver = driver;

    public byte[]? GetScreenshotPng() =>
        ((OpenQA.Selenium.ITakesScreenshot)_driver).GetScreenshot().AsByteArray;

    public string? GetPageSource() => _driver.PageSource;

    public string? GetLogs(string logType) =>
        string.Join(Environment.NewLine, _driver.Manage().Logs.GetLog(logType));
}
```

### Examples

#### Simple test

```csharp
[TmsFact]
[ExternalId("appium_example")]
public void Appium_Example()
{
    var listener = new AppiumListener()
        .SaveScreenshots(true)
        .SavePageSource(true)
        .SetDriver(session);
    try
    {
        _driver.Navigate().GoToUrl("https://testit.software/");
    }
    catch
    {
        listener.OnFail();
        throw;
    }
}
```

# Contributing

You can help to develop the project. Any contributions are **greatly appreciated**.

* If you have suggestions for adding or removing projects, feel free
  to [open an issue](https://github.com/testit-tms/adapters-dotnet/issues/new) to discuss it, or create a direct pull
  request after you edit the *README.md* file with necessary changes.
* Make sure to check your spelling and grammar.
* Create individual PR for each suggestion.
* Read the [Code Of Conduct](https://github.com/testit-tms/adapters-dotnet/blob/main/CODE_OF_CONDUCT.md) before posting
  your first idea as well.

# License

Distributed under the Apache-2.0 License.
See [LICENSE](https://github.com/testit-tms/adapters-dotnet/blob/main/LICENSE.md) for more information.
