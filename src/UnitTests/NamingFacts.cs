using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace NanoByte.CodeGeneration;

/// <summary>
/// Ensures that names that are C# keywords or collide with each other result in valid code.
/// </summary>
public class NamingFacts : CSharpTypeFactsBase
{
    private static readonly CSharpIdentifier
        _myClass = new("Namespace1", "MyClass"),
        _threadingTimer = new("System.Threading", "Timer"),
        _timersTimer = new("System.Timers", "Timer"),
        _void = new(null, "void");

    private static readonly List<MetadataReference> _references =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
       .Split(Path.PathSeparator)
       .Select(x => (MetadataReference)MetadataReference.CreateFromFile(x))
       .ToList();

    /// <summary>
    /// Asserts that the generated code matches and that it compiles, optionally together with some additional code.
    /// </summary>
    private static void AssertCompiles(CSharpType type, string expected, string additionalCode = "")
    {
        Assert(type, expected);

        CSharpCompilation.Create(
                              "Test",
                              [CSharpSyntaxTree.ParseText(type.ToSyntax().ToFullString()), CSharpSyntaxTree.ParseText(additionalCode)],
                              _references,
                              new(OutputKind.DynamicallyLinkedLibrary))
                         .GetDiagnostics()
                         .Where(x => x.Severity == DiagnosticSeverity.Error)
                         .Should().BeEmpty();
    }

    [Fact]
    public void EscapesKeywordsInMembers()
        => AssertCompiles(new CSharpClass(new("Namespace1.event", "class"))
        {
            BaseConstructor = new(new("Other.namespace", "base"))
            {
                Parameters =
                {
                    new(CSharpIdentifier.Int, "in"),
                    new(CSharpIdentifier.Int, "out") {Value = 1}
                }
            },
            Properties = {new(CSharpIdentifier.Int, "object") {HasSetter = true}},
            Methods =
            {
                new(CSharpIdentifier.Int, "return")
                {
                    Parameters = {new(CSharpIdentifier.Int, "params")},
                    BodyExpression = "@params"
                }
            }
        }, @"using Other.@namespace;

namespace Namespace1.@event
{
    public partial class @class : @base
    {
        public @class(int @in) : base(@in, @out: 1)
        {
        }

        public int @object { get; set; }

        public int @return(int @params) => @params;
    }
}", additionalCode: "namespace Other.@namespace { public class @base { public @base(int @in, int @out) {} } }");

    [Fact]
    public void EscapesKeywordsInEnums()
        => AssertCompiles(new CSharpEnum(new("Namespace1", "enum"))
        {
            Values = {new("default"), new("Normal"), new("value")}
        }, @"namespace Namespace1
{
    public enum @enum
    {
        @default,
        Normal,
        value
    }
}");

    [Fact]
    public void EscapesKeywordsInAttributes()
        => AssertCompiles(new CSharpClass(_myClass)
        {
            Attributes = {new(new("Attributes", "classAttribute")) {NamedArguments = {("static", 1)}}}
        }, @"using Attributes;

namespace Namespace1
{
    [classAttribute(@static = 1)]
    public partial class MyClass
    {
    }
}", additionalCode: "namespace Attributes { public class classAttribute : System.Attribute { public int @static; } }");

    [Fact]
    public void EscapesContextualKeywordsOnlyInTypeNames()
        => AssertCompiles(new CSharpClass(new("Namespace1", "record"))
        {
            Properties =
            {
                new(new("Models", "required"), "value"),
                new(new(null, "dynamic"), "Dynamic"),
                new(new(null, "nint"), "NativeInt")
            }
        }, @"using Models;

namespace Namespace1
{
    public partial class @record
    {
        public @required value { get; }
        public dynamic Dynamic { get; }
        public nint NativeInt { get; }
    }
}", additionalCode: "namespace Models { public class @required {} }");

    [Fact]
    public void DoesNotEscapeBuiltInTypes()
        => AssertCompiles(new CSharpInterface(new("Namespace1", "IMyInterface"))
        {
            Methods = {new(_void, "Do") {Parameters = {new(new(null, "decimal"), "a"), new(new(null, "byte", nullable: true), "b")}}}
        }, @"namespace Namespace1
{
    public partial interface IMyInterface
    {
        void Do(decimal a, byte? b);
    }
}");

    [Fact]
    public void EscapedNamesHaveUnescapedValue()
        => new CSharpClass(new("Namespace1", "class")).ToSyntax()
                                                      .DescendantTokens()
                                                      .Should().Contain(x => x.Text == "@class" && x.ValueText == "class");

    [Fact]
    public void QualifiesTypesWithSameName()
        => AssertCompiles(new CSharpClass(_myClass)
        {
            Properties =
            {
                new(_threadingTimer.ToNullable(), "A") {Summary = "Doc A"},
                new(CSharpIdentifier.ListOf(_timersTimer), "B"),
                new(CSharpIdentifier.Uri, "C")
            }
        }, @"using System;
using System.Collections.Generic;
using System.Threading;
using System.Timers;

namespace Namespace1
{
    public partial class MyClass
    {
        /// <summary>
        /// Doc A
        /// </summary>
        public global::System.Threading.Timer? A { get; }
        public List<global::System.Timers.Timer> B { get; }
        public Uri C { get; }
    }
}");

    [Fact]
    public void KeepsDocumentationOnQualifiedInterfaceMembers()
        => AssertCompiles(new CSharpInterface(new("Namespace1", "IMyInterface"))
        {
            Properties =
            {
                new(_threadingTimer, "A") {Summary = "Doc A"},
                new(_timersTimer, "B") {Summary = "Doc B"}
            }
        }, @"using System.Threading;
using System.Timers;

namespace Namespace1
{
    public partial interface IMyInterface
    {
        /// <summary>
        /// Doc A
        /// </summary>
        global::System.Threading.Timer A { get; }

        /// <summary>
        /// Doc B
        /// </summary>
        global::System.Timers.Timer B { get; }
    }
}");

    [Fact]
    public void QualifiesTypesWithSameNameAsDeclaredType()
        => AssertCompiles(new CSharpClass(new("Namespace1", "Timer"))
        {
            Properties =
            {
                new(new("Namespace1", "Timer"), "Own"),
                new(_timersTimer, "Other") {Initializer = new(_timersTimer)}
            }
        }, @"using System.Timers;

namespace Namespace1
{
    public partial class Timer
    {
        public Timer Own { get; }
        public global::System.Timers.Timer Other { get; } = new global::System.Timers.Timer();
    }
}");

    [Fact]
    public void QualifiesTypesWithSameNameAsNamespace()
        => AssertCompiles(new CSharpClass(new("MyApp.Timer.Models", "MyClass"))
        {
            Properties = {new(_timersTimer, "A")}
        }, @"using System.Timers;

namespace MyApp.Timer.Models
{
    public partial class MyClass
    {
        public global::System.Timers.Timer A { get; }
    }
}");

    [Fact]
    public void QualifiesBaseTypesAndExplicitInterfaces()
    {
        CSharpIdentifier interfaceA = new("A", "IFoo") {TypeArguments = {CSharpIdentifier.Int}},
                         interfaceB = new("B", "IFoo") {TypeArguments = {CSharpIdentifier.Int}};

        AssertCompiles(new CSharpClass(_myClass)
        {
            Interfaces = {interfaceA, interfaceB},
            Methods =
            {
                new(CSharpIdentifier.Int, "Get") {ExplicitInterface = interfaceA, BodyExpression = "1"},
                new(CSharpIdentifier.Int, "Get") {ExplicitInterface = interfaceB, BodyExpression = "2"}
            }
        }, @"using A;
using B;

namespace Namespace1
{
    public partial class MyClass : global::A.IFoo<int>, global::B.IFoo<int>
    {
        int global::A.IFoo<int>.Get() => 1;
        int global::B.IFoo<int>.Get() => 2;
    }
}", additionalCode: "namespace A { public interface IFoo<T> { T Get(); } } namespace B { public interface IFoo<T> { T Get(); } }");
    }

    [Fact]
    public void QualifiesAttributesWithSameName()
        => AssertCompiles(new CSharpClass(_myClass)
        {
            Attributes = {new(new("A", "FooAttribute")), new(new("B", "FooAttribute")) {Arguments = {new CSharpIdentifier("A", "Bar")}}}
        }, @"using A;
using B;

namespace Namespace1
{
    [global::A.Foo]
    [global::B.Foo(typeof(Bar))]
    public partial class MyClass
    {
    }
}", additionalCode: "namespace A { public class Bar {} public class FooAttribute : System.Attribute {} } namespace B { public class FooAttribute(System.Type t) : System.Attribute {} }");

    [Fact]
    public void QualifiesNestedTypes()
        => AssertCompiles(new CSharpClass(_myClass)
        {
            Properties = {new(new("A", "Outer.Inner"), "A"), new(new("B", "Outer"), "B")}
        }, @"using A;
using B;

namespace Namespace1
{
    public partial class MyClass
    {
        public global::A.Outer.Inner A { get; }
        public global::B.Outer B { get; }
    }
}", additionalCode: "namespace A { public class Outer { public class Inner {} } } namespace B { public class Outer {} }");

    [Fact]
    public void DoesNotQualifyTypesThatDifferInNumberOfTypeArguments()
        => AssertCompiles(new CSharpClass(_myClass)
        {
            Properties =
            {
                new(new("System.Collections", "IEnumerable"), "A"),
                new(new("System.Collections.Generic", "IEnumerable") {TypeArguments = {CSharpIdentifier.Int}}, "B")
            }
        }, @"using System.Collections;
using System.Collections.Generic;

namespace Namespace1
{
    public partial class MyClass
    {
        public IEnumerable A { get; }
        public IEnumerable<int> B { get; }
    }
}");
}
