using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using PrimaryConstructorConverter;

namespace PrimaryConstructorConverterTests;

public class UnitTests
{
    private static string ConvertPrimaryConstructors(string sourceCode)
    {
        var tree = CSharpSyntaxTree.ParseText(sourceCode);
        var root = (CompilationUnitSyntax)tree.GetRoot();

        var rewriter = new PrimaryConstructorRewriter();
        var newRoot = rewriter.Visit(root);

        return newRoot.ToFullString();
    }

    [Fact]
    public void ConvertSimpleClassWithPrimaryConstructor()
    {
        var input = """
public class Person(string name, int age)
{
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that class declaration no longer has primary constructor
        Assert.Contains("public class Person", result);
        Assert.DoesNotContain("public class Person(", result);

        // Check fields and assignments
        Assert.Contains("private readonly string _name;", result);
        Assert.Contains("private readonly int _age;", result);
        Assert.Contains("public Person(string name, int age)", result);
        Assert.Contains("_name = name;", result);
        Assert.Contains("_age = age;", result);
    }

    [Fact]
    public void ConvertClassWithPrimaryConstructorAndMethod()
    {
        var input = """
public class Person(string name, int age)
{
    public string GetInfo() => $"{name} is {age} years old";
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that class declaration no longer has primary constructor
        Assert.Contains("public class Person{", result);
        Assert.DoesNotContain("public class Person(", result);

        // Check fields and assignments
        Assert.Contains("private readonly string _name;", result);
        Assert.Contains("private readonly int _age;", result);
        Assert.Contains("public Person(string name, int age)", result);
        Assert.Contains("_name = name;", result);
        Assert.Contains("_age = age;", result);
        Assert.Contains("$\"{_name} is {_age} years old\"", result);
    }

    [Fact]
    public void ConvertClassWithMultipleParameters()
    {
        var input = """
public class Employee(string firstName, string lastName, int employeeId, decimal salary)
{
    public string GetFullName() => $"{firstName} {lastName}";
    public decimal GetAnnualSalary() => salary * 12;
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that class declaration no longer has primary constructor
        Assert.Contains("public class Employee{", result);
        Assert.DoesNotContain("public class Employee(", result);

        // Check fields and assignments
        Assert.Contains("private readonly string _firstName;", result);
        Assert.Contains("private readonly string _lastName;", result);
        Assert.Contains("private readonly int _employeeId;", result);
        Assert.Contains("private readonly decimal _salary;", result);
        Assert.Contains("public Employee(string firstName, string lastName, int employeeId, decimal salary)", result);
        Assert.Contains("_firstName = firstName;", result);
        Assert.Contains("_lastName = lastName;", result);
        Assert.Contains("_employeeId = employeeId;", result);
        Assert.Contains("_salary = salary;", result);
    }

    [Fact]
    public void ConvertRecordWithPrimaryConstructor()
    {
        var input = """
public record Person(string Name, int Age);
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that record declaration no longer has primary constructor
        Assert.Contains("public record Person", result);
        Assert.DoesNotContain("public record Person(", result);

        // Check fields and assignments
        Assert.Contains("public string Name", result);
        Assert.Contains("get;", result);
        Assert.Contains("init;", result);
        Assert.Contains("public int Age", result);
        Assert.Contains("public Person(string Name, int Age)", result);
        Assert.Contains("Name = Name;", result);
        Assert.Contains("Age = Age;", result);
    }

    [Fact]
    public void ConvertRecordWithBody()
    {
        var input = """
public record Product(string Name, decimal Price)
{
    public decimal GetTaxAmount() => Price * 0.1m;
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that record declaration no longer has primary constructor
        Assert.Contains("public record Product", result);
        Assert.DoesNotContain("public record Product(", result);

        // Check fields and assignments
        Assert.Contains("public string Name", result);
        Assert.Contains("get;", result);
        Assert.Contains("init;", result);
        Assert.Contains("public decimal Price", result);
        Assert.Contains("public Product(string Name, decimal Price)", result);
        Assert.Contains("public decimal GetTaxAmount() => Price * 0.1m;", result);
    }

    [Fact]
    public void ConvertStructWithPrimaryConstructor()
    {
        var input = """
public struct Point(int x, int y)
{
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that struct declaration no longer has primary constructor
        Assert.Contains("public struct Point", result);
        Assert.DoesNotContain("public struct Point(", result);

        // Check fields and assignments
        Assert.Contains("private readonly int _x;", result);
        Assert.Contains("private readonly int _y;", result);
        Assert.Contains("public Point(int x, int y)", result);
        Assert.Contains("_x = x;", result);
        Assert.Contains("_y = y;", result);
    }

    [Fact]
    public void ConvertStructWithPrimaryConstructorAndMethod()
    {
        var input = """
public struct Point(int x, int y)
{
    public double GetDistance() => Math.Sqrt(x * x + y * y);
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that struct declaration no longer has primary constructor
        Assert.Contains("public struct Point", result);
        Assert.DoesNotContain("public struct Point(", result);

        // Check fields and assignments
        Assert.Contains("private readonly int _x;", result);
        Assert.Contains("private readonly int _y;", result);
        Assert.Contains("public Point(int x, int y)", result);
        Assert.Contains("Math.Sqrt(_x * _x + _y * _y)", result);
    }

    [Fact]
    public void DoesNotModifyClassWithoutPrimaryConstructor()
    {
        var input = """
public class Person
{
    public string Name { get; set; }
    public int Age { get; set; }
}
""";

        var result = ConvertPrimaryConstructors(input);

        Assert.Equal(NormalizeWhitespace(input), NormalizeWhitespace(result));
    }

    [Fact]
    public void DoesNotModifyRecordWithoutPrimaryConstructor()
    {
        var input = """
public record Person
{
    public string Name { get; init; }
    public int Age { get; init; }
}
""";

        var result = ConvertPrimaryConstructors(input);

        Assert.Equal(NormalizeWhitespace(input), NormalizeWhitespace(result));
    }

    [Fact]
    public void ConvertClassWithGenericTypeParameter()
    {
        var input = """
public class Container<T>(T value)
{
    public T GetValue() => value;
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that class declaration no longer has primary constructor
        Assert.Contains("public class Container<T>", result);
        Assert.DoesNotContain("public class Container<T>(", result);

        // Check fields and assignments
        Assert.Contains("private readonly T _value;", result);
        Assert.Contains("public Container(T value)", result);
        Assert.Contains("_value = value;", result);
        Assert.Contains("public T GetValue() => _value;", result);
    }

    [Fact]
    public void ConvertClassWithComplexTypeParameters()
    {
        var input = """
public class Service(ILogger logger, IConfiguration config)
{
    public void Log(string message) => logger.LogInformation(message);
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that class declaration no longer has primary constructor
        Assert.Contains("public class Service", result);
        Assert.DoesNotContain("public class Service(", result);

        // Check fields and assignments
        Assert.Contains("private readonly ILogger _logger;", result);
        Assert.Contains("private readonly IConfiguration _config;", result);
        Assert.Contains("public Service(ILogger logger, IConfiguration config)", result);
        Assert.Contains("_logger.LogInformation(message)", result);
    }

    [Fact]
    public void ConvertClassWithPropertyAccessingParameter()
    {
        var input = """
public class Person(string name)
{
    public string Name => name.ToUpper();
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that class declaration no longer has primary constructor
        Assert.Contains("public class Person", result);
        Assert.DoesNotContain("public class Person(", result);

        // Check fields and assignments
        Assert.Contains("private readonly string _name;", result);
        Assert.Contains("public string Name => _name.ToUpper();", result);
    }

    [Fact]
    public void ConvertClassWithFieldAndParameter()
    {
        var input = """
public class Calculator(int initialValue)
{
  private int current = initialValue;
    public int GetCurrent() => current;
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that class declaration no longer has primary constructor
        Assert.Contains("public class Calculator", result);
        Assert.DoesNotContain("public class Calculator(", result);

        // Check fields and assignments
        Assert.Contains("private readonly int _initialValue;", result);
        Assert.Contains("_initialValue = initialValue;", result);
        Assert.Contains("private int current = _initialValue;", result);
    }

    [Fact]
    public void ConvertMultipleClassesInSameFile()
    {
        var input = """
public class Person(string name)
{
 public string GetName() => name;
}

public class Employee(string name, int id)
{
    public string GetInfo() => $"{name} - {id}";
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that class declarations no longer have primary constructors
        Assert.DoesNotContain("public class Person(", result);
        Assert.DoesNotContain("public class Employee(", result);

        // Check Person class conversion
        Assert.Contains("private readonly string _name;", result);
        Assert.Contains("public Person(string name)", result);

        // Check Employee class conversion
        Assert.Contains("private readonly int _id;", result);
        Assert.Contains("public Employee(string name, int id)", result);
    }

    [Fact]
    public void ConvertClassWithNamespace()
    {
        var input = """
namespace MyApp;

public class Person(string name, int age)
{
    public string GetInfo() => $"{name} is {age}";
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that class declaration no longer has primary constructor
        Assert.Contains("public class Person", result);
        Assert.DoesNotContain("public class Person(", result);

        Assert.Contains("namespace MyApp;", result);
        Assert.Contains("private readonly string _name;", result);
        Assert.Contains("private readonly int _age;", result);
        Assert.Contains("$\"{_name} is {_age}\"", result);
    }

    [Fact]
    public void ConvertClassWithUsings()
    {
        var input = """
using System;
using System.Collections.Generic;

public class Person(string name)
{
    public string GetName() => name;
}
""";

        var result = ConvertPrimaryConstructors(input);

        // Check that class declaration no longer has primary constructor
        Assert.Contains("public class Person", result);
        Assert.DoesNotContain("public class Person(", result);

        Assert.Contains("using System;", result);
        Assert.Contains("using System.Collections.Generic;", result);
        Assert.Contains("private readonly string _name;", result);
    }

    private static string NormalizeWhitespace(string text)
    {
        return string.Join(" ", text.Split(new[] { ' ', '\r', '\n', '\t' },
            StringSplitOptions.RemoveEmptyEntries));
    }
}
