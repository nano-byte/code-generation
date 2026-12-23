# Identifiers

Every generated type is referenced by a <xref:NanoByte.CodeGeneration.CSharpIdentifier>, which captures the namespace, name, nullability and generic type arguments of a type. The library tracks identifiers throughout your model so that the correct `using` directives can be emitted automatically.

```csharp
var myModel = new CSharpIdentifier(ns: "MyApp.Models", name: "MyModel");
var nullableModel = myModel.ToNullable();
var modelList = CSharpIdentifier.ListOf(myModel);
var lookup = CSharpIdentifier.DictionaryOf(CSharpIdentifier.String, myModel);
```

## Built-in types

Convenience accessors are provided for common built-in types:

- `CSharpIdentifier.Bool`
- `CSharpIdentifier.Int`
- `CSharpIdentifier.Long`
- `CSharpIdentifier.Float`
- `CSharpIdentifier.Double`
- `CSharpIdentifier.String`
- `CSharpIdentifier.Object`
- `CSharpIdentifier.Uri`

These emit the corresponding C# keywords (or imported types) rather than fully qualified names.

## Generics

Set <xref:NanoByte.CodeGeneration.CSharpIdentifier.TypeArguments> via a collection initializer to construct a generic type reference:

```csharp
var endpoint = new CSharpIdentifier("TypedRest.Endpoints.Generic", "ICollectionEndpoint")
{
    TypeArguments = {new CSharpIdentifier("MyApp.Models", "MyModel")}
};
```

## Deriving identifiers

- `ToNullable()` returns a copy with <xref:NanoByte.CodeGeneration.CSharpIdentifier.Nullable> set to `true`.
- `ToNonNullable()` returns a copy with <xref:NanoByte.CodeGeneration.CSharpIdentifier.Nullable> set to `false`. Useful for stripping nullability off a type that flows in from elsewhere, e.g. a collection property that is always initialized.
- `ToInterface()` returns a copy with an `I` prepended to the name. Useful when generating matching interface types alongside classes.

## Name collisions

Types are referenced by their short names. When a short name would be ambiguous or refer to something else, a fully qualified name such as `global::System.Timers.Timer` is emitted instead. This happens when:

- types with the same name from different namespaces are used together,
- a type has the same name as the type being generated or another type used from its namespace, or
- a type has the same name as a namespace that is visible from the generated type.

Only types and namespaces that are part of your model are considered. Expressions you provide as strings (e.g. <xref:NanoByte.CodeGeneration.CSharpMethod.BodyExpression>) are emitted as-is.

## Keywords

Names that are C# keywords are automatically escaped, e.g. a property named `class` is emitted as `@class`. Specify names without the `@`. In expressions you provide as strings you need to escape keywords yourself.
