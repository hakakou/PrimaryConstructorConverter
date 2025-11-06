using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace PrimaryConstructorConverter;

public class PrimaryConstructorRewriter : CSharpSyntaxRewriter
{
    public override SyntaxNode? VisitClassDeclaration(ClassDeclarationSyntax node)
    {
        // Check if this class has a primary constructor
        if (node.ParameterList == null || node.ParameterList.Parameters.Count == 0)
        {
            return base.VisitClassDeclaration(node);
        }

        // Extract primary constructor parameters
        var parameters = node.ParameterList.Parameters;

        // Create fields for each parameter
        var fields = new List<MemberDeclarationSyntax>();
        var constructorAssignments = new List<StatementSyntax>();

        foreach (var param in parameters)
        {
            string fieldName = $"_{ToCamelCase(param.Identifier.Text)}";
            string paramName = param.Identifier.Text;

            // Create a private readonly field
            var fieldDeclaration = SyntaxFactory.FieldDeclaration(
                SyntaxFactory.VariableDeclaration(param.Type!)
                .AddVariables(
                  SyntaxFactory.VariableDeclarator(fieldName)))
                .AddModifiers(
                  SyntaxFactory.Token(SyntaxKind.PrivateKeyword).WithTrailingTrivia(SyntaxFactory.Space),
                  SyntaxFactory.Token(SyntaxKind.ReadOnlyKeyword).WithTrailingTrivia(SyntaxFactory.Space))
                .WithLeadingTrivia(SyntaxFactory.Whitespace("    "))
                .WithTrailingTrivia(SyntaxFactory.CarriageReturnLineFeed);

            fields.Add(fieldDeclaration);

            // Create assignment statement for constructor
            var assignment = SyntaxFactory.ExpressionStatement(
                SyntaxFactory.AssignmentExpression(
                  SyntaxKind.SimpleAssignmentExpression,
                  SyntaxFactory.IdentifierName(fieldName),
                  SyntaxFactory.IdentifierName(paramName))
                .WithOperatorToken(SyntaxFactory.Token(SyntaxKind.EqualsToken)
                  .WithLeadingTrivia(SyntaxFactory.Space)
                  .WithTrailingTrivia(SyntaxFactory.Space)))
              .WithLeadingTrivia(SyntaxFactory.Whitespace("  "))
              .WithTrailingTrivia(SyntaxFactory.CarriageReturnLineFeed);

            constructorAssignments.Add(assignment);
        }

        // Create standard constructor
        var constructor = SyntaxFactory.ConstructorDeclaration(node.Identifier)
          .AddModifiers(SyntaxFactory.Token(SyntaxKind.PublicKeyword).WithTrailingTrivia(SyntaxFactory.Space))
          .WithParameterList(node.ParameterList)
          .WithBody(SyntaxFactory.Block(constructorAssignments))
          .WithLeadingTrivia(SyntaxFactory.Whitespace("    "))
          .WithTrailingTrivia(SyntaxFactory.CarriageReturnLineFeed);

        // Remove primary constructor parameter list from class declaration
        var newNode = node.WithParameterList(null);

        // Find where to insert the fields and constructor
        // Insert fields at the beginning, then constructor
        var newMembers = new List<MemberDeclarationSyntax>();
        newMembers.AddRange(fields);
        newMembers.Add(constructor);

        // Add existing members, but need to update any references to primary constructor parameters
        var parameterNames = parameters.Select(p => p.Identifier.Text).ToHashSet();

        foreach (var member in newNode.Members)
        {
            var updatedMember = new PrimaryConstructorParameterRewriter(parameterNames).Visit(member);
            if (updatedMember != null)
            {
                newMembers.Add((MemberDeclarationSyntax)updatedMember);
            }
        }

        newNode = newNode.WithMembers(SyntaxFactory.List(newMembers));

        return base.VisitClassDeclaration(newNode);
    }

    public override SyntaxNode? VisitRecordDeclaration(RecordDeclarationSyntax node)
    {
        // Check if this record has a primary constructor
        if (node.ParameterList == null || node.ParameterList.Parameters.Count == 0)
        {
            return base.VisitRecordDeclaration(node);
        }

        // For records with primary constructors, convert to class-style
        var parameters = node.ParameterList.Parameters;

        // Create properties for each parameter
        var properties = new List<MemberDeclarationSyntax>();
        var constructorAssignments = new List<StatementSyntax>();

        foreach (var param in parameters)
        {
            string propName = param.Identifier.Text;

            // Create a public property with init accessor
            var property = SyntaxFactory.PropertyDeclaration(param.Type!, propName)
              .AddModifiers(SyntaxFactory.Token(SyntaxKind.PublicKeyword).WithTrailingTrivia(SyntaxFactory.Space))
              .AddAccessorListAccessors(
                SyntaxFactory.AccessorDeclaration(SyntaxKind.GetAccessorDeclaration)
                .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken)),
                SyntaxFactory.AccessorDeclaration(SyntaxKind.InitAccessorDeclaration)
                .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken)))
              .WithLeadingTrivia(SyntaxFactory.Whitespace("    "))
              .WithTrailingTrivia(SyntaxFactory.CarriageReturnLineFeed);

            properties.Add(property);

            // Create assignment statement for constructor
            var assignment = SyntaxFactory.ExpressionStatement(
                SyntaxFactory.AssignmentExpression(
                  SyntaxKind.SimpleAssignmentExpression,
                  SyntaxFactory.IdentifierName(propName),
                  SyntaxFactory.IdentifierName(propName))
                .WithOperatorToken(SyntaxFactory.Token(SyntaxKind.EqualsToken)
                  .WithLeadingTrivia(SyntaxFactory.Space)
                  .WithTrailingTrivia(SyntaxFactory.Space)))
              .WithLeadingTrivia(SyntaxFactory.Whitespace("  "))
              .WithTrailingTrivia(SyntaxFactory.CarriageReturnLineFeed);

            constructorAssignments.Add(assignment);
        }

        // Create standard constructor
        var constructor = SyntaxFactory.ConstructorDeclaration(node.Identifier)
          .AddModifiers(SyntaxFactory.Token(SyntaxKind.PublicKeyword).WithTrailingTrivia(SyntaxFactory.Space))
          .WithParameterList(node.ParameterList)
          .WithBody(SyntaxFactory.Block(constructorAssignments))
          .WithLeadingTrivia(SyntaxFactory.Whitespace("    "))
          .WithTrailingTrivia(SyntaxFactory.CarriageReturnLineFeed);

        // Remove primary constructor parameter list
        var newNode = node.WithParameterList(null);

        // Add properties and constructor
        var newMembers = new List<MemberDeclarationSyntax>();
        newMembers.AddRange(properties);
        newMembers.Add(constructor);
        newMembers.AddRange(newNode.Members);

        newNode = newNode.WithMembers(SyntaxFactory.List(newMembers));

        return base.VisitRecordDeclaration(newNode);
    }

    public override SyntaxNode? VisitStructDeclaration(StructDeclarationSyntax node)
    {
        // Check if this struct has a primary constructor
        if (node.ParameterList == null || node.ParameterList.Parameters.Count == 0)
        {
            return base.VisitStructDeclaration(node);
        }

        // Extract primary constructor parameters
        var parameters = node.ParameterList.Parameters;

        // Create fields for each parameter
        var fields = new List<MemberDeclarationSyntax>();
        var constructorAssignments = new List<StatementSyntax>();

        foreach (var param in parameters)
        {
            string fieldName = $"_{ToCamelCase(param.Identifier.Text)}";
            string paramName = param.Identifier.Text;

            // Create a private readonly field
            var fieldDeclaration = SyntaxFactory.FieldDeclaration(
                SyntaxFactory.VariableDeclaration(param.Type!)
                .AddVariables(
                  SyntaxFactory.VariableDeclarator(fieldName)))
              .AddModifiers(
                SyntaxFactory.Token(SyntaxKind.PrivateKeyword).WithTrailingTrivia(SyntaxFactory.Space),
                SyntaxFactory.Token(SyntaxKind.ReadOnlyKeyword).WithTrailingTrivia(SyntaxFactory.Space))
              .WithLeadingTrivia(SyntaxFactory.Whitespace("  "))
              .WithTrailingTrivia(SyntaxFactory.CarriageReturnLineFeed);

            fields.Add(fieldDeclaration);

            // Create assignment statement for constructor
            var assignment = SyntaxFactory.ExpressionStatement(
                SyntaxFactory.AssignmentExpression(
                  SyntaxKind.SimpleAssignmentExpression,
                  SyntaxFactory.IdentifierName(fieldName),
                  SyntaxFactory.IdentifierName(paramName))
                .WithOperatorToken(SyntaxFactory.Token(SyntaxKind.EqualsToken)
                  .WithLeadingTrivia(SyntaxFactory.Space)
                  .WithTrailingTrivia(SyntaxFactory.Space)))
              .WithLeadingTrivia(SyntaxFactory.Whitespace(" "))
              .WithTrailingTrivia(SyntaxFactory.CarriageReturnLineFeed);

            constructorAssignments.Add(assignment);
        }

        // Create standard constructor
        var constructor = SyntaxFactory.ConstructorDeclaration(node.Identifier)
          .AddModifiers(SyntaxFactory.Token(SyntaxKind.PublicKeyword).WithTrailingTrivia(SyntaxFactory.Space))
          .WithParameterList(node.ParameterList)
          .WithBody(SyntaxFactory.Block(constructorAssignments))
          .WithLeadingTrivia(SyntaxFactory.Whitespace("    "))
          .WithTrailingTrivia(SyntaxFactory.CarriageReturnLineFeed);

        // Remove primary constructor parameter list from struct declaration
        var newNode = node.WithParameterList(null);

        // Insert fields at the beginning, then constructor
        var newMembers = new List<MemberDeclarationSyntax>();
        newMembers.AddRange(fields);
        newMembers.Add(constructor);

        // Add existing members with updated parameter references
        var parameterNames = parameters.Select(p => p.Identifier.Text).ToHashSet();

        foreach (var member in newNode.Members)
        {
            var updatedMember = new PrimaryConstructorParameterRewriter(parameterNames).Visit(member);
            if (updatedMember != null)
            {
                newMembers.Add((MemberDeclarationSyntax)updatedMember);
            }
        }

        newNode = newNode.WithMembers(SyntaxFactory.List(newMembers));

        return base.VisitStructDeclaration(newNode);
    }

    private static string ToCamelCase(string text)
    {
        if (string.IsNullOrEmpty(text) || char.IsLower(text[0]))
            return text;
        return char.ToLower(text[0]) + text.Substring(1);
    }
}
