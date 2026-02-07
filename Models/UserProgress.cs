namespace SharpPractice.Models;

/// <summary>
/// Tracks user progress on problems
/// </summary>
public class UserProgress
{
    public int Id { get; set; }
    public string ProblemId { get; set; } = string.Empty;
    public ProgressStatus Status { get; set; }
    public int AttemptCount { get; set; }
    public DateTime? FirstAttemptedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public TimeSpan TotalTimeSpent { get; set; }
    public string? LastSubmittedCode { get; set; }
}

public enum ProgressStatus
{
    NotStarted,
    InProgress,
    Completed
}
