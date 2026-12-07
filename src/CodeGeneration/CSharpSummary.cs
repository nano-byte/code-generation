// Copyright Bastian Eicher
// Licensed under the MIT License

using System.Xml;
using System.Xml.Linq;

namespace NanoByte.CodeGeneration;

/// <summary>
/// The content of a <c>&lt;summary&gt;</c> XML documentation comment.
/// </summary>
public sealed class CSharpSummary
{
    /// <summary>
    /// The XML documentation markup.
    /// </summary>
    public string Xml { get; }

    private CSharpSummary(string xml)
    {
        Xml = xml;
    }

    /// <summary>
    /// Creates a summary from plain text. Characters with special meaning in XML are escaped.
    /// </summary>
    public static CSharpSummary FromText(string text)
        => new(new XText(NormalizeNewLines(text ?? throw new ArgumentNullException(nameof(text)))).ToString());

    /// <summary>
    /// Creates a summary from XML documentation markup.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="xml"/> is not well-formed XML content.</exception>
    public static CSharpSummary FromXml(string xml)
    {
        xml = NormalizeNewLines(xml ?? throw new ArgumentNullException(nameof(xml)));
        try
        {
            XElement.Parse("<summary>" + xml + "</summary>");
        }
        catch (XmlException ex)
        {
            throw new ArgumentException($"Not well-formed XML documentation markup: {ex.Message}", nameof(xml), ex);
        }
        return new(xml);
    }

    public static implicit operator CSharpSummary?(string? text)
        => text == null ? null : FromText(text);

    private static string NormalizeNewLines(string value)
        => value.Replace("\r\n", "\n").Replace('\r', '\n');

    /// <summary>
    /// Returns the XML documentation markup.
    /// </summary>
    public override string ToString()
        => Xml;
}
