// Copyright Bastian Eicher
// Licensed under the MIT License

using System.Text;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace NanoByte.CodeGeneration;

/// <summary>
/// Extension methods for <see cref="SyntaxNode"/>s.
/// </summary>
internal static class SyntaxExtensions
{
    /// <summary>
    /// Returns a copy of the Roslyn <paramref name="node"/> with an XML documentation comment containing the <paramref name="summary"/> added.
    /// </summary>
    internal static TSyntax WithDocumentation<TSyntax>(this TSyntax node, CSharpSummary? summary)
        where TSyntax : SyntaxNode
    {
        if (summary == null || summary.Xml.Length == 0) return node;

        var comment = new StringBuilder("/// <summary>\n");
        foreach (string line in summary.Xml.Split('\n'))
            comment.Append("/// ").Append(line).Append('\n');
        comment.Append("/// </summary>\n");

        var trivia = ParseLeadingTrivia(comment.ToString())
           .Select(x => x.GetStructure() is DocumentationCommentTriviaSyntax structure
                ? Trivia((DocumentationCommentTriviaSyntax)XmlTextMerger.Instance.Visit(structure))
                : x);
        return node.WithLeadingTrivia(TriviaList(trivia));
    }

    /// <summary>
    /// Merges adjacent text and entity tokens (e.g. <c>a&amp;lt;b</c>) into single tokens.
    /// Otherwise <c>NormalizeWhitespace()</c> would insert spaces between them.
    /// </summary>
    private sealed class XmlTextMerger() : CSharpSyntaxRewriter(visitIntoStructuredTrivia: true)
    {
        public static readonly XmlTextMerger Instance = new();

        public override SyntaxNode VisitXmlText(XmlTextSyntax node)
        {
            var tokens = new List<SyntaxToken>();
            var text = new StringBuilder();
            var value = new StringBuilder();
            var leadingTrivia = default(SyntaxTriviaList);

            void Flush()
            {
                if (text.Length == 0) return;
                tokens.Add(XmlTextLiteral(leadingTrivia, text.ToString(), value.ToString(), TriviaList()));
                text.Clear();
                value.Clear();
            }

            foreach (var token in node.TextTokens)
            {
                bool mergeable = token.IsKind(SyntaxKind.XmlTextLiteralToken) || token.IsKind(SyntaxKind.XmlEntityLiteralToken);
                if (!mergeable || token.HasLeadingTrivia || token.HasTrailingTrivia)
                    Flush();

                if (mergeable && !token.HasTrailingTrivia)
                {
                    if (text.Length == 0) leadingTrivia = token.LeadingTrivia;
                    text.Append(token.Text);
                    value.Append(token.ValueText);
                }
                else tokens.Add(token);
            }
            Flush();

            return node.WithTextTokens(TokenList(tokens));
        }
    }

    /// <summary>
    /// Converts a <paramref name="value"/> to a Roslyn literal expression.
    /// </summary>
    internal static LiteralExpressionSyntax ToLiteralSyntax(this object value)
        => value switch
        {
            bool x => LiteralExpression(x ? SyntaxKind.TrueLiteralExpression : SyntaxKind.FalseLiteralExpression),
            int x => LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(x)),
            long x => LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(x)),
            float x => LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(x)),
            double x => LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(x)),
            string x => LiteralExpression(SyntaxKind.StringLiteralExpression, Literal(x)),
            _ => throw new InvalidOperationException($"{value} is not a literal/constant value.")
        };
}
