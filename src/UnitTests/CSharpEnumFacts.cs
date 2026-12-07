using AwesomeAssertions;

namespace NanoByte.CodeGeneration;

public class CSharpEnumFacts : CSharpTypeFactsBase
{
    [Fact]
    public void GeneratesCorrectCode()
    {
        var myEnum = new CSharpIdentifier(ns: "Namespace1", name: "MyEnum");
        var dummyAttribute = new CSharpAttribute(new CSharpIdentifier("Attributes", "DummyAttribute"))
        {
            Arguments = {"myValue"},
            NamedArguments = {("Extra", "extra")}
        };

        Assert(new CSharpEnum(myEnum)
        {
            Summary = "My enum\nDetails",
            Values =
            {
                new CSharpEnumValue("Value1")
                {
                    Summary = "My value 1",
                    Attributes = {dummyAttribute}
                },
                new CSharpEnumValue("Value2")
                {
                    Summary = "My value 2",
                    Attributes = {dummyAttribute}
                }
            }
        }, @"using Attributes;

namespace Namespace1
{
    /// <summary>
    /// My enum
    /// Details
    /// </summary>
    public enum MyEnum
    {
        /// <summary>
        /// My value 1
        /// </summary>
        [Dummy(""myValue"", Extra = ""extra"")]
        Value1,
        /// <summary>
        /// My value 2
        /// </summary>
        [Dummy(""myValue"", Extra = ""extra"")]
        Value2
    }
}");
    }

    [Fact]
    public void EscapesTextSummaries()
    {
        Assert(new CSharpEnum(new CSharpIdentifier("Namespace1", "MyEnum"))
        {
            Summary = "Compares a < b && c > d\r\n<b>not bold</b>",
            Values = {new CSharpEnumValue("Value1")}
        }, @"namespace Namespace1
{
    /// <summary>
    /// Compares a &lt; b &amp;&amp; c &gt; d
    /// &lt;b&gt;not bold&lt;/b&gt;
    /// </summary>
    public enum MyEnum
    {
        Value1
    }
}");
    }

    [Fact]
    public void GeneratesXmlSummaries()
    {
        Assert(new CSharpEnum(new CSharpIdentifier("Namespace1", "MyEnum"))
        {
            Summary = CSharpSummary.FromXml("Uses <c>List&lt;T&gt;</c>, <b>x</b>y and a&amp;b.\n<para>See <see href=\"https://example.com/\">docs</see>.</para>"),
            Values =
            {
                new CSharpEnumValue("Value1") {Summary = CSharpSummary.FromXml("<b>Bold</b>")}
            }
        }, @"namespace Namespace1
{
    /// <summary>
    /// Uses <c>List&lt;T&gt;</c>, <b>x</b>y and a&amp;b.
    /// <para>See <see href=""https://example.com/"">docs</see>.</para>
    /// </summary>
    public enum MyEnum
    {
        /// <summary>
        /// <b>Bold</b>
        /// </summary>
        Value1
    }
}");
    }

    [Fact]
    public void RejectsMalformedXmlSummaries()
    {
        var action = () => CSharpSummary.FromXml("<b>unclosed");
        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void GeneratesTypeOfAttributeArguments()
    {
        var myEnum = new CSharpIdentifier(ns: "Namespace1", name: "MyEnum");

        Assert(new CSharpEnum(myEnum)
        {
            Attributes =
            {
                new CSharpAttribute(new CSharpIdentifier("Attributes", "ConverterAttribute"))
                {
                    Arguments = {new CSharpIdentifier("Converters", "EnumConverter") {TypeArguments = {myEnum}}},
                    NamedArguments = {("Fallback", new CSharpIdentifier("Fallbacks", "FallbackConverter"))}
                }
            },
            Values = {new CSharpEnumValue("Value1")}
        }, @"using Attributes;
using Converters;
using Fallbacks;

namespace Namespace1
{
    [Converter(typeof(EnumConverter<MyEnum>), Fallback = typeof(FallbackConverter))]
    public enum MyEnum
    {
        Value1
    }
}");
    }

    [Fact]
    public void GeneratesExplicitUnderlyingValues()
    {
        Assert(new CSharpEnum(new CSharpIdentifier("Namespace1", "MyEnum"))
        {
            Values =
            {
                new CSharpEnumValue("Off") {Value = 0},
                new CSharpEnumValue("On") {Value = 5}
            }
        }, @"namespace Namespace1
{
    public enum MyEnum
    {
        Off = 0,
        On = 5
    }
}");
    }
}
