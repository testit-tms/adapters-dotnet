# Appium companion contract (cross-language)

Same contract as Java/Python/JS companions. Package: `TestIT.Adapter.Appium`.

## Roles

- Framework adapter (`TestIT.Adapter`, `TestIT.Adapter.XUnit`, SpecFlow): lifecycle, modes, sync-storage, metadata
- `TestIT.Adapter.Core`: client / `Adapter` / `AdapterManager`
- `Tms.Adapter.Appium`: FAIL artifacts + optional UI steps

## Toggles

| Method | Description |
|--------|-------------|
| `SaveScreenshots(true)` | PNG on `OnFail()` |
| `SavePageSource(true)` | page/XML on `OnFail()` |
| `SaveLogs("driver")` | logs on `OnFail()` |
| `IncludeAppiumSteps(true)` | `BeforeCommand` / `AfterCommand` |
| `SetDriver(session)` | bind `IAppiumSession` |

UI steps require explicit `BeforeCommand` / `AfterCommand`. Framework steps (`[Step]`) remain in the framework adapter and can wrap Appium UI steps.

## Non-goals

No adapterMode / sync-storage / metadata in this package.
