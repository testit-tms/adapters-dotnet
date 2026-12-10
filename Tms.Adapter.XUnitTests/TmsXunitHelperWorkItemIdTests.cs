using Moq;
using Tms.Adapter.Core.Attributes;
using Tms.Adapter.Core.Service;
using Tms.Adapter.XUnit;
using Xunit.Abstractions;
using Xunit.Sdk;
using ITestMethod = Xunit.Abstractions.ITestMethod;

namespace Tms.Adapter.XUnitTests;

[TestClass]
public class TmsXunitHelperWorkItemIdTests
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
    }

    [TestCleanup]
    public void CleanupTest()
    {
        AdapterManager.ClearInstance();
        Environment.SetEnvironmentVariable("TMS_DISABLE_NETWORK", null);
    }

    [TestMethod]
    public void StartTestCase_WorkItemId_SetsSingularId()
    {
        var testCase = CreateTestCaseWithAttributes(
            new DisplayNameAttribute("Sample display"),
            new ExternalIdAttribute("sample-external-id"),
            new WorkItemIdAttribute("12345"));

        TmsXunitHelper.StartTestContainer(CreateStarting(testCase));
        TmsXunitHelper.StartTestCase(CreateCaseMessage(testCase));

        Assert.AreEqual(1, testCase.TestResult!.WorkItemIds.Count);
        Assert.AreEqual("12345", testCase.TestResult.WorkItemIds[0]);
    }

    [TestMethod]
    public void StartTestCase_WorkItemId_NotOverwrittenByDeprecatedWorkItemIds()
    {
        var testCase = CreateTestCaseWithAttributes(
            new DisplayNameAttribute("Sample display"),
            new ExternalIdAttribute("sample-external-id"),
            new WorkItemIdAttribute("12345"),
            new WorkItemIdsAttribute("999", "888"));

        TmsXunitHelper.StartTestContainer(CreateStarting(testCase));
        TmsXunitHelper.StartTestCase(CreateCaseMessage(testCase));

        Assert.AreEqual(1, testCase.TestResult!.WorkItemIds.Count);
        Assert.AreEqual("12345", testCase.TestResult.WorkItemIds[0]);
    }

    private static TmsXunitTestCase CreateTestCaseWithAttributes(params Attribute[] attributes)
    {
        var attributeInfos = attributes
            .Select(attr =>
            {
                var mock = new Mock<IReflectionAttributeInfo>();
                mock.SetupGet(a => a.Attribute).Returns(attr);
                return mock.Object;
            })
            .Cast<IAttributeInfo>()
            .ToList();

        var methodMock = new Mock<IMethodInfo>();
        methodMock.Setup(m => m.Name).Returns("SampleTest");
        methodMock.Setup(m => m.GetParameters()).Returns(new List<IParameterInfo>());
        // IMethodInfo.GetCustomAttributes(Type) is an extension over the string overload.
        methodMock
            .Setup(m => m.GetCustomAttributes(It.IsAny<string>()))
            .Returns(attributeInfos);

        var classMock = new Mock<ITypeInfo>();
        classMock.SetupGet(c => c.Name).Returns("SampleNamespace.SampleClass");

        var testClassMock = new Mock<ITestClass>();
        testClassMock.SetupGet(c => c.Class).Returns(classMock.Object);

        var testMethodMock = new Mock<ITestMethod>();
        testMethodMock.SetupGet(m => m.Method).Returns(methodMock.Object);
        testMethodMock.SetupGet(m => m.TestClass).Returns(testClassMock.Object);

        return new TmsXunitTestCase(
            Mock.Of<IMessageSink>(),
            TestMethodDisplay.ClassAndMethod,
            testMethodMock.Object);
    }

    private static ITestCaseStarting CreateStarting(TmsXunitTestCase testCase)
    {
        var mock = new Mock<ITestCaseStarting>();
        mock.SetupGet(m => m.TestCase).Returns(testCase);
        return mock.Object;
    }

    private static ITestCaseMessage CreateCaseMessage(TmsXunitTestCase testCase)
    {
        var mock = new Mock<ITestClassConstructionFinished>();
        mock.SetupGet(m => m.TestCase).Returns(testCase);
        return mock.Object;
    }
}
