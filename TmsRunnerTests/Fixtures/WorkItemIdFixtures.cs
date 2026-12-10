using Tms.Adapter.Attributes;

namespace TmsRunnerTests.Fixtures;

public static class WorkItemIdFixtures
{
    [WorkItemId("12345")]
    public static void WithSingularWorkItemId()
    {
    }

    [WorkItemId("12345")]
    [WorkItemIds("999", "888")]
    public static void WithSingularAndDeprecatedPlural()
    {
    }
}
