namespace SharpPractice.Models;

/// <summary>
/// A suggestion for improving code style or using modern C# practices
/// </summary>
public class StyleSuggestion
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? BetterWay { get; set; }
    public int? Line { get; set; }
    public SuggestionSeverity Severity { get; set; } = SuggestionSeverity.Suggestion;
    public string Category { get; set; } = "Style";
    
    /// <summary>
    /// If true, this suggestion conflicts with problem requirements and is for educational purposes only
    /// </summary>
    public bool IsTheoretical { get; set; }
    
    /// <summary>
    /// Explanation of why this suggestion can't be applied (e.g., "The problem requires GetArea() method")
    /// </summary>
    public string? TheoreticalReason { get; set; }
}

public enum SuggestionSeverity
{
    Info,
    Suggestion,
    Warning
}

/// <summary>
/// Rule definition for modern practice checks (stored in problem JSON)
/// </summary>
public class ModernPracticeRule
{
    public string Id { get; set; } = string.Empty;
    public string Pattern { get; set; } = string.Empty;
    public ModernPracticeRuleType Type { get; set; } = ModernPracticeRuleType.Regex;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? BetterWay { get; set; }
    public SuggestionSeverity Severity { get; set; } = SuggestionSeverity.Suggestion;
}

public enum ModernPracticeRuleType
{
    Regex,
    SyntaxPattern,
    Analyzer
}
