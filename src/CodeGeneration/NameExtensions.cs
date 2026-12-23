// Copyright Bastian Eicher
// Licensed under the MIT License

using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace NanoByte.CodeGeneration;

/// <summary>
/// Helper methods for emitting names as valid C# code.
/// </summary>
internal static class NameExtensions
{
    /// <summary>
    /// The kind of annotation used to track the namespace of type references that were emitted as short names.
    /// </summary>
    private const string NamespaceAnnotation = "NanoByte.CodeGeneration.Namespace";

    /// <summary>
    /// Returns a Roslyn identifier token for the <paramref name="name"/>. Prepends an <c>@</c> if it is a C# keyword.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="isType">Indicates whether this is the name of a type. These can also clash with contextual keywords such as <c>record</c>.</param>
    public static SyntaxToken ToIdentifierToken(this string name, bool isType = false)
        => name.IsKeyword(isType)
            ? VerbatimIdentifier(TriviaList(ElasticMarker), name, name, TriviaList(ElasticMarker))
            : Identifier(name);

    /// <summary>
    /// Indicates whether the <paramref name="name"/> is a C# keyword.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="includeContextual">Indicates whether to also include contextual keywords such as <c>record</c>.</param>
    public static bool IsKeyword(this string name, bool includeContextual = false)
        => SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None
        || (includeContextual && SyntaxFacts.GetContextualKeywordKind(name) != SyntaxKind.None);

    /// <summary>
    /// Returns a Roslyn syntax for a namespace.
    /// </summary>
    public static NameSyntax ToNamespaceSyntax(this string ns)
        => ns.Split('.')
             .Select(NameSyntax (x) => IdentifierName(x.ToIdentifierToken()))
             .Aggregate((left, right) => QualifiedName(left, (SimpleNameSyntax)right));

    /// <summary>
    /// Records the namespace a type reference belongs to, for later use by <see cref="QualifyCollidingNames{TSyntax}"/>.
    /// </summary>
    public static NameSyntax WithNamespace(this NameSyntax name, string? ns)
        => name.WithAdditionalAnnotations(new SyntaxAnnotation(NamespaceAnnotation, ns ?? ""));

    /// <summary>
    /// Replaces short names of types that would be ambiguous or refer to something else with fully qualified names.
    /// </summary>
    /// <param name="node">The type declaration containing the type references.</param>
    /// <param name="declaredType">The identifier of the type being declared.</param>
    /// <param name="namespaces">All namespaces known to exist.</param>
    public static TSyntax QualifyCollidingNames<TSyntax>(this TSyntax node, CSharpIdentifier declaredType, IEnumerable<string> namespaces)
        where TSyntax : SyntaxNode
    {
        string ownNamespace = declaredType.Namespace ?? "";
        var references = node.GetAnnotatedNodes(NamespaceAnnotation)
                             .OfType<NameSyntax>()
                             .ToDictionary(x => x, x => (Namespace: GetNamespace(x), Key: GetLookupKey(x)));

        var ambiguous = new HashSet<(string, int)>(
            references.Values
                      .Append((Namespace: ownNamespace, Key: (declaredType.Name, 0)))
                      .GroupBy(x => x.Key, x => x.Namespace)
                      .Where(x => x.Distinct().Count() > 1)
                      .Select(x => x.Key));
        var shadowing = GetVisibleNamespaceNames(ownNamespace, namespaces);

        // Types in the own namespace take precedence over imported ones, so they can always use their short name.
        // Types without a namespace may be type parameters, so they cannot be qualified.
        var colliding = references
                       .Where(x => x.Value.Namespace != "" && x.Value.Namespace != ownNamespace)
                       .Where(x => ambiguous.Contains(x.Value.Key) || (x.Value.Key.Arity == 0 && shadowing.Contains(x.Value.Key.Name)))
                       .Select(x => x.Key);
        return node.ReplaceNodes(colliding, (original, rewritten) => Qualify(rewritten, GetNamespace(original)));
    }

    private static string GetNamespace(NameSyntax name)
        => name.GetAnnotations(NamespaceAnnotation).First().Data!;

    /// <summary>
    /// Returns the part of a type reference that the C# compiler looks up in the imported namespaces.
    /// </summary>
    private static (string Name, int Arity) GetLookupKey(NameSyntax reference)
    {
        var name = reference;
        while (name is QualifiedNameSyntax qualified) name = qualified.Left; // Nested types

        string text = ((SimpleNameSyntax)name).Identifier.ValueText;
        if (reference.Parent is AttributeSyntax && !text.EndsWith("Attribute")) text += "Attribute";
        return (text, name.Arity);
    }

    /// <summary>
    /// Returns the short names by which <paramref name="namespaces"/> can be referenced from within <paramref name="ownNamespace"/>.
    /// These take precedence over imported types.
    /// </summary>
    private static HashSet<string> GetVisibleNamespaceNames(string ownNamespace, IEnumerable<string> namespaces)
    {
        var result = new HashSet<string>();
        string[] own = ownNamespace.Split('.');
        foreach (string[] parts in namespaces.Append(ownNamespace).Select(x => x.Split('.')))
        {
            result.Add(parts[0]);
            for (int i = 1; i < parts.Length && i <= own.Length && parts[i - 1] == own[i - 1]; i++)
                result.Add(parts[i]);
        }
        return result;
    }

    private static NameSyntax Qualify(NameSyntax name, string ns)
    {
        static NameSyntax Append(NameSyntax left, NameSyntax right)
            => right is QualifiedNameSyntax qualified
                ? QualifiedName(Append(left, qualified.Left), qualified.Right)
                : QualifiedName(left, (SimpleNameSyntax)right);

        static NameSyntax AddGlobal(NameSyntax x)
            => x is QualifiedNameSyntax qualified
                ? QualifiedName(AddGlobal(qualified.Left), qualified.Right)
                : AliasQualifiedName(IdentifierName(Token(SyntaxKind.GlobalKeyword)), (SimpleNameSyntax)x);

        // The name may be the first token of a member and therefore carry its documentation comment
        return Append(AddGlobal(ns.ToNamespaceSyntax()), name.WithoutLeadingTrivia())
           .WithLeadingTrivia(name.GetLeadingTrivia());
    }
}
