using TmsRunner.Utils;

namespace TmsRunnerTests.Utils;

[TestClass]
public class HtmlEscapeUtilsTests
{
    [TestMethod]
    public void EscapeHtmlTags_QuotedAttributeAndSurroundingText_EscapesOnlyTag()
    {
        const string input = "value < 10 and <a title=\"x > y\">link</a> and value > 1";
        const string expected = "value < 10 and &lt;a title=\"x &gt; y\"&gt;link&lt;/a&gt; and value > 1";

        Assert.AreEqual(expected, HtmlEscapeUtils.EscapeHtmlTags(input));
    }

    [TestMethod]
    public void EscapeHtmlTags_PythonTracebackToken_RemainsUnchanged()
    {
        const string input = "in <module>: value < 10";

        Assert.AreEqual(input, HtmlEscapeUtils.EscapeHtmlTags(input));
    }
}
