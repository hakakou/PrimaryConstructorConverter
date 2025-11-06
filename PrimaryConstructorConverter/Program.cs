using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using PrimaryConstructorConverter;

if (args.Length == 0)
{
    Console.WriteLine("Usage: PrimaryConstructorConverter <path-to-cs-file>");
    Console.WriteLine("Converts C# primary constructors to standard constructors.");
    Console.WriteLine("Output is written to stdout.");
    return 1;
}

string filePath = args[0];

if (!File.Exists(filePath))
{
    Console.Error.WriteLine($"Error: File not found: {filePath}");
    return 1;
}

try
{
    string sourceCode = await File.ReadAllTextAsync(filePath);
    string convertedCode = ConvertPrimaryConstructors(sourceCode);

    // Write the converted code to stdout
    Console.Write(convertedCode);

    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error processing file: {ex.Message}");
    return 1;
}

static string ConvertPrimaryConstructors(string sourceCode)
{
    var tree = CSharpSyntaxTree.ParseText(sourceCode);
    var root = (CompilationUnitSyntax)tree.GetRoot();

    var rewriter = new PrimaryConstructorRewriter();
    var newRoot = rewriter.Visit(root);

    return newRoot.ToFullString();
}
