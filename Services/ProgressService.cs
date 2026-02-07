using System.IO;
using LiteDB;
using SharpPractice.Models;

namespace SharpPractice.Services;

/// <summary>
/// Tracks user progress using LiteDB
/// </summary>
public class ProgressService : IDisposable
{
    private readonly LiteDatabase _db;
    private readonly ILiteCollection<UserProgress> _progressCollection;

    public ProgressService()
    {
        var dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SharpPractice",
            "progress.db");

        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        
        _db = new LiteDatabase(dbPath);
        _progressCollection = _db.GetCollection<UserProgress>("progress");
        _progressCollection.EnsureIndex(x => x.ProblemId, unique: true);
    }

    public UserProgress GetProgress(string problemId)
    {
        return _progressCollection.FindOne(x => x.ProblemId == problemId) 
            ?? new UserProgress { ProblemId = problemId, Status = ProgressStatus.NotStarted };
    }

    public List<UserProgress> GetAllProgress()
    {
        return _progressCollection.FindAll().ToList();
    }

    public void SaveProgress(UserProgress progress)
    {
        var existing = _progressCollection.FindOne(x => x.ProblemId == progress.ProblemId);
        if (existing != null)
        {
            progress.Id = existing.Id;
            _progressCollection.Update(progress);
        }
        else
        {
            _progressCollection.Insert(progress);
        }
    }

    public void MarkStarted(string problemId)
    {
        var progress = GetProgress(problemId);
        if (progress.Status == ProgressStatus.NotStarted)
        {
            progress.Status = ProgressStatus.InProgress;
            progress.FirstAttemptedAt = DateTime.Now;
        }
        progress.AttemptCount++;
        SaveProgress(progress);
    }

    public void MarkCompleted(string problemId, string submittedCode)
    {
        var progress = GetProgress(problemId);
        progress.Status = ProgressStatus.Completed;
        progress.CompletedAt = DateTime.Now;
        progress.LastSubmittedCode = submittedCode;
        SaveProgress(progress);
    }

    public void UpdateTimeSpent(string problemId, TimeSpan additionalTime)
    {
        var progress = GetProgress(problemId);
        progress.TotalTimeSpent += additionalTime;
        SaveProgress(progress);
    }

    public void SaveCode(string problemId, string code)
    {
        var progress = GetProgress(problemId);
        progress.LastSubmittedCode = code;
        SaveProgress(progress);
    }

    public ProgressStats GetStats()
    {
        var allProgress = GetAllProgress();
        return new ProgressStats
        {
            TotalAttempted = allProgress.Count(p => p.Status != ProgressStatus.NotStarted),
            TotalCompleted = allProgress.Count(p => p.Status == ProgressStatus.Completed),
            TotalTimeSpent = TimeSpan.FromTicks(allProgress.Sum(p => p.TotalTimeSpent.Ticks))
        };
    }

    public void Dispose()
    {
        _db.Dispose();
    }
}

public class ProgressStats
{
    public int TotalAttempted { get; set; }
    public int TotalCompleted { get; set; }
    public TimeSpan TotalTimeSpent { get; set; }
}
