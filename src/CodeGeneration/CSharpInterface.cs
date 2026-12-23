// Copyright Bastian Eicher
// Licensed under the MIT License

using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace NanoByte.CodeGeneration;

/// <summary>
/// Describes a C# interface for which code can be generated.
/// </summary>
/// <param name="identifier">The fully qualified name of the interface.</param>
public class CSharpInterface(CSharpIdentifier identifier) : CSharpType(identifier)
{
    /// <summary>
    /// A list of interfaces this type implements.
    /// </summary>
    public List<CSharpIdentifier> Interfaces { get; } = new();

    /// <summary>
    /// A list of properties this type exposes.
    /// </summary>
    public List<CSharpProperty> Properties { get; } = new();

    /// <summary>
    /// A list of indexers this type exposes.
    /// </summary>
    public List<CSharpIndexer> Indexers { get; } = new();

    /// <summary>
    /// A list of methods this type exposes.
    /// </summary>
    public List<CSharpMethod> Methods { get; } = new();

    /// <inheritdoc/>
    protected override MemberDeclarationSyntax GetMemberDeclaration()
    {
        var declaration = GetTypeDeclaration()
                         .AddModifiers(Token(SyntaxKind.PublicKeyword), Token(SyntaxKind.PartialKeyword))
                         .WithMembers(List(GetMemberDeclarations()));

        var baseTypes = GetBaseTypes().ToList();
        return baseTypes.Any()
            ? declaration.WithBaseList(BaseList(SeparatedList(baseTypes)))
            : declaration;
    }

    /// <summary>
    /// Returns a Roslyn syntax for the type.
    /// </summary>
    protected virtual TypeDeclarationSyntax GetTypeDeclaration()
        => InterfaceDeclaration(Identifier.Name.ToIdentifierToken(isType: true));

    /// <inheritdoc/>
    protected override ISet<string> GetNamespaces()
    {
        var namespaces = base.GetNamespaces();

        foreach (string ns in Interfaces.SelectMany(x => x.GetNamespaces()))
            namespaces.Add(ns);

        foreach (string ns in Properties.SelectMany(x => x.GetNamespaces()))
            namespaces.Add(ns);

        foreach (string ns in Indexers.SelectMany(x => x.GetNamespaces()))
            namespaces.Add(ns);

        foreach (string ns in Methods.SelectMany(x => x.GetNamespaces()))
            namespaces.Add(ns);

        return namespaces;
    }

    /// <summary>
    /// Returns a list of Roslyn syntax for references to base types of this type.
    /// </summary>
    protected virtual IEnumerable<BaseTypeSyntax> GetBaseTypes()
        => Interfaces.Select(x => SimpleBaseType(x.ToSyntax()));

    /// <summary>
    /// Returns a list of Roslyn syntax for members of this type.
    /// </summary>
    protected virtual IEnumerable<MemberDeclarationSyntax> GetMemberDeclarations()
    {
        foreach (var property in Properties)
            yield return property.ToSyntax();

        foreach (var indexer in Indexers)
            yield return indexer.ToSyntax();

        foreach (var method in Methods)
            yield return method.ToSyntax();
    }
}
