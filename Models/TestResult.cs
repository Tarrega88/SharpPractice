namespace SharpPractice.Models;

/// <summary>
/// Result of running tests against user code
/// </summary>
public class TestResult
{
    public bool Success { get; set; }
    public string TestName { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public TestResultType Type { get; set; }
}

public enum TestResultType
{
    Structure,
    Behavior,
    Compilation
}

public class CompilationResult
{
    public bool Success { get; set; }
    public List<CompilationError> Errors { get; set; } = new();
    public byte[]? AssemblyBytes { get; set; }
}

public class CompilationError
{
    public string Message { get; set; } = string.Empty;
    public int Line { get; set; }
    public int Column { get; set; }
    public string Severity { get; set; } = "Error";
}

public class SubmissionResult
{
    public bool Compiled { get; set; }
    public List<CompilationError> CompilationErrors { get; set; } = new();
    public List<TestResult> TestResults { get; set; } = new();
    public List<StyleSuggestion> StyleSuggestions { get; set; } = new();
    public bool AllTestsPassed => Compiled && TestResults.All(t => t.Success);
    public int PassedCount => TestResults.Count(t => t.Success);
    public int TotalCount => TestResults.Count;
    
    /// <summary>
    /// Style suggestions that can be applied to this problem
    /// </summary>
    public List<StyleSuggestion> ActionableSuggestions => StyleSuggestions.Where(s => !s.IsTheoretical).ToList();
    
    /// <summary>
    /// Style suggestions that conflict with problem requirements (educational only)
    /// </summary>
    public List<StyleSuggestion> TheoreticalSuggestions => StyleSuggestions.Where(s => s.IsTheoretical).ToList();
}
