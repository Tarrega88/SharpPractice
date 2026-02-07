using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharpPractice.Models;
using SharpPractice.Services;

namespace SharpPractice.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly ProblemService _problemService;
    private readonly ProgressService _progressService;
    private readonly TestRunnerService _testRunner;
    private DateTime _sessionStartTime;

    [ObservableProperty]
    private Dictionary<ProblemCategory, List<ProblemListItem>> _problemsByCategory = new();

    [ObservableProperty]
    private ProblemListItem? _selectedProblemItem;

    [ObservableProperty]
    private Problem? _currentProblem;

    [ObservableProperty]
    private string _userCode = string.Empty;

    [ObservableProperty]
    private SubmissionResult? _lastResult;

    [ObservableProperty]
    private bool _isRunning;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private int _currentHintIndex = -1;

    [ObservableProperty]
    private string? _currentHint;

    [ObservableProperty]
    private ProgressStats _stats = new();

    [ObservableProperty]
    private bool _showSolution;

    [ObservableProperty]
    private bool _showTheoreticalSuggestions;

    public MainViewModel(ProblemService problemService, ProgressService progressService, TestRunnerService testRunner)
    {
        _problemService = problemService;
        _progressService = progressService;
        _testRunner = testRunner;
    }

    public async Task InitializeAsync()
    {
        var grouped = await _problemService.GetProblemsGroupedByCategoryAsync();
        var allProgress = _progressService.GetAllProgress();

        ProblemsByCategory = grouped.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.Select(p =>
            {
                var progress = allProgress.FirstOrDefault(pr => pr.ProblemId == p.Id);
                return new ProblemListItem
                {
                    Problem = p,
                    Status = progress?.Status ?? ProgressStatus.NotStarted
                };
            }).ToList()
        );

        Stats = _progressService.GetStats();
    }

    partial void OnSelectedProblemItemChanged(ProblemListItem? value)
    {
        if (value != null)
        {
            LoadProblem(value.Problem);
        }
    }

    private void LoadProblem(Problem problem)
    {
        // Save time for previous problem
        if (CurrentProblem != null)
        {
            var elapsed = DateTime.Now - _sessionStartTime;
            _progressService.UpdateTimeSpent(CurrentProblem.Id, elapsed);
        }

        CurrentProblem = problem;
        var progress = _progressService.GetProgress(problem.Id);
        UserCode = progress.LastSubmittedCode ?? problem.StarterCode;
        LastResult = null;
        CurrentHintIndex = -1;
        CurrentHint = null;
        ShowSolution = false;
        StatusMessage = $"Loaded: {problem.Title}";
        _sessionStartTime = DateTime.Now;
    }

    [RelayCommand]
    private async Task RunTestsAsync()
    {
        if (CurrentProblem == null || IsRunning)
            return;

        IsRunning = true;
        StatusMessage = "Compiling and running tests...";

        try
        {
            // Mark as started and save code
            _progressService.MarkStarted(CurrentProblem.Id);
            _progressService.SaveCode(CurrentProblem.Id, UserCode);

            // Run on background thread
            LastResult = await Task.Run(() => _testRunner.RunTests(UserCode, CurrentProblem));

            if (!LastResult.Compiled)
            {
                StatusMessage = $"Compilation failed with {LastResult.CompilationErrors.Count} error(s)";
            }
            else if (LastResult.AllTestsPassed)
            {
                StatusMessage = "All tests passed!";
                _progressService.MarkCompleted(CurrentProblem.Id, UserCode);
                UpdateProblemStatus(CurrentProblem.Id, ProgressStatus.Completed);
            }
            else
            {
                StatusMessage = $"Passed {LastResult.PassedCount}/{LastResult.TotalCount} tests";
            }

            Stats = _progressService.GetStats();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsRunning = false;
        }
    }

    [RelayCommand]
    private void ShowNextHint()
    {
        if (CurrentProblem == null || CurrentProblem.Hints.Count == 0)
            return;

        CurrentHintIndex = Math.Min(CurrentHintIndex + 1, CurrentProblem.Hints.Count - 1);
        CurrentHint = CurrentProblem.Hints[CurrentHintIndex];
    }

    [RelayCommand]
    private void RevealSolution()
    {
        ShowSolution = true;
    }

    [RelayCommand]
    private void CopySolution()
    {
        if (CurrentProblem != null)
        {
            System.Windows.Clipboard.SetText(CurrentProblem.Solution);
            StatusMessage = "Solution copied to clipboard";
        }
    }

    [RelayCommand]
    private void ResetCode()
    {
        if (CurrentProblem != null)
        {
            UserCode = CurrentProblem.StarterCode;
            LastResult = null;
            CurrentHintIndex = -1;
            CurrentHint = null;
            StatusMessage = "Code reset to starter template";
        }
    }

    private void UpdateProblemStatus(string problemId, ProgressStatus status)
    {
        foreach (var category in ProblemsByCategory.Values)
        {
            var item = category.FirstOrDefault(p => p.Problem.Id == problemId);
            if (item != null)
            {
                item.Status = status;
                break;
            }
        }
    }
}

public partial class ProblemListItem : ObservableObject
{
    public required Problem Problem { get; set; }

    [ObservableProperty]
    private ProgressStatus _status;
}
