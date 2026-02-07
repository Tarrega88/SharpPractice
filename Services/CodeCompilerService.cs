using System.IO;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using SharpPractice.Models;

namespace SharpPractice.Services;

/// <summary>
/// Compiles and executes user C# code using Roslyn
/// </summary>
public class CodeCompilerService
{
    private readonly List<MetadataReference> _references;

    public CodeCompilerService()
    {
        // Add standard references needed for most code
        _references = new List<MetadataReference>
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Console).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(ICollection<>).Assembly.Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Collections").Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Linq").Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Linq.Expressions").Location),
        };

        // Add netstandard reference
        var netstandard = Assembly.Load("netstandard");
        _references.Add(MetadataReference.CreateFromFile(netstandard.Location));
    }

    public CompilationResult Compile(string sourceCode)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(sourceCode);

        var compilation = CSharpCompilation.Create(
            assemblyName: $"UserSubmission_{Guid.NewGuid():N}",
            syntaxTrees: new[] { syntaxTree },
            references: _references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                .WithOptimizationLevel(OptimizationLevel.Debug)
                .WithPlatform(Platform.AnyCpu));

        using var ms = new MemoryStream();
        EmitResult emitResult = compilation.Emit(ms);

        if (!emitResult.Success)
        {
            var errors = emitResult.Diagnostics
                .Where(d => d.Severity == DiagnosticSeverity.Error)
                .Select(d =>
                {
                    var lineSpan = d.Location.GetLineSpan();
                    return new CompilationError
                    {
                        Message = d.GetMessage(),
                        Line = lineSpan.StartLinePosition.Line + 1,
                        Column = lineSpan.StartLinePosition.Character + 1,
                        Severity = d.Severity.ToString()
                    };
                })
                .ToList();

            return new CompilationResult { Success = false, Errors = errors };
        }

        return new CompilationResult 
        { 
            Success = true, 
            AssemblyBytes = ms.ToArray() 
        };
    }

    public Assembly? LoadAssembly(byte[] assemblyBytes)
    {
        return Assembly.Load(assemblyBytes);
    }
}
