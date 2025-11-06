using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PrimaryConstructorConverter;

// This rewriter updates references to primary constructor parameters to use field names
public class PrimaryConstructorParameterRewriter : CSharpSyntaxRewriter
{
    private readonly HashSet<string> _parameterNames;

    public PrimaryConstructorParameterRewriter(HashSet<string> parameterNames)
    {
        _parameterNames = parameterNames;
    }

    public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
    {
        // If this identifier refers to a primary constructor parameter, convert it to field reference
        if (_parameterNames.Contains(node.Identifier.Text))
        {
            string fieldName = $"_{ToCamelCase(node.Identifier.Text)}";
            return SyntaxFactory.IdentifierName(fieldName)
              .WithLeadingTrivia(node.GetLeadingTrivia())
              .WithTrailingTrivia(node.GetTrailingTrivia());
        }

        return base.VisitIdentifierName(node);
    }

    private static string ToCamelCase(string text)
    {
        if (string.IsNullOrEmpty(text) || char.IsLower(text[0]))
            return text;
        return char.ToLower(text[0]) + text.Substring(1);
    }
}
