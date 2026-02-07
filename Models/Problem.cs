namespace SharpPractice.Models;

/// <summary>
/// Represents a practice problem
/// </summary>
public class Problem
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ProblemCategory Category { get; set; }
    public int Difficulty { get; set; } // 1-5 stars
    public string StarterCode { get; set; } = string.Empty;
    public string Solution { get; set; } = string.Empty;
    public List<string> Hints { get; set; } = new();
    public List<TestCase> TestCases { get; set; } = new();
    public List<StructureTest> StructureTests { get; set; } = new();
    public List<ModernPracticeRule>? ModernPracticeRules { get; set; }
}

public enum ProblemCategory
{
    Fundamentals,
    Encapsulation,
    Inheritance,
    Polymorphism,
    Composition,
    SOLID
}

/// <summary>
/// Behavioral test - does the code produce the right output?
/// </summary>
public class TestCase
{
    public string Name { get; set; } = string.Empty;
    public string SetupCode { get; set; } = string.Empty;
    public string AssertCode { get; set; } = string.Empty;
    public string ExpectedMessage { get; set; } = string.Empty;
}

/// <summary>
/// Structure test - does the code have the right design?
/// </summary>
public class StructureTest
{
    public string Name { get; set; } = string.Empty;
    public StructureTestType Type { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public string MemberName { get; set; } = string.Empty;
    public Dictionary<string, object> Assertions { get; set; } = new();
}

public enum StructureTestType
{
    ClassExists,
    FieldExists,
    PropertyExists,
    MethodExists,
    ImplementsInterface,
    InheritsFrom,
    IsAbstract,
    IsSealed,
    AccessModifier
}
