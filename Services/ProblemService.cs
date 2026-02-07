using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using SharpPractice.Models;

namespace SharpPractice.Services;

/// <summary>
/// Loads and manages the problem bank from JSON files
/// </summary>
public class ProblemService
{
    private readonly string _problemsPath;
    private readonly JsonSerializerOptions _jsonOptions;
    private List<Problem>? _cachedProblems;

    public ProblemService()
    {
        _problemsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Problems");
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            Converters = { new JsonStringEnumConverter() }
        };
    }

    public async Task<List<Problem>> GetAllProblemsAsync()
    {
        if (_cachedProblems != null)
            return _cachedProblems;

        _cachedProblems = new List<Problem>();

        if (!Directory.Exists(_problemsPath))
            return _cachedProblems;

        var jsonFiles = Directory.GetFiles(_problemsPath, "*.json", SearchOption.AllDirectories);

        foreach (var file in jsonFiles)
        {
            try
            {
                var json = await File.ReadAllTextAsync(file);
                var problems = JsonSerializer.Deserialize<List<Problem>>(json, _jsonOptions);
                if (problems != null)
                {
                    _cachedProblems.AddRange(problems);
                }
            }
            catch (Exception ex)
            {
                // Log error but continue loading other files
                Console.WriteLine($"Error loading {file}: {ex.Message}");
            }
        }

        return _cachedProblems;
    }

    public async Task<Problem?> GetProblemByIdAsync(string id)
    {
        var problems = await GetAllProblemsAsync();
        return problems.FirstOrDefault(p => p.Id == id);
    }

    public async Task<List<Problem>> GetProblemsByCategoryAsync(ProblemCategory category)
    {
        var problems = await GetAllProblemsAsync();
        return problems.Where(p => p.Category == category).OrderBy(p => p.Difficulty).ToList();
    }

    public async Task<Dictionary<ProblemCategory, List<Problem>>> GetProblemsGroupedByCategoryAsync()
    {
        var problems = await GetAllProblemsAsync();
        return problems
            .GroupBy(p => p.Category)
            .ToDictionary(g => g.Key, g => g.OrderBy(p => p.Difficulty).ToList());
    }

    public void ClearCache()
    {
        _cachedProblems = null;
    }
}
