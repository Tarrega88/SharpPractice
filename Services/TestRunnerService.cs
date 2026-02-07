using System.Reflection;
using System.Text.Json;
using SharpPractice.Models;

namespace SharpPractice.Services;

/// <summary>
/// Runs tests against compiled user code
/// </summary>
public class TestRunnerService
{
    private readonly CodeCompilerService _compiler;
    private readonly StyleAnalyzerService _styleAnalyzer;

    public TestRunnerService(CodeCompilerService compiler, StyleAnalyzerService styleAnalyzer)
    {
        _compiler = compiler;
        _styleAnalyzer = styleAnalyzer;
    }

    /// <summary>
    /// Helper to get boolean value from assertion dictionary (handles JsonElement)
    /// </summary>
    private static bool GetBoolAssertion(object value)
    {
        return value switch
        {
            bool b => b,
            JsonElement je when je.ValueKind == JsonValueKind.True => true,
            JsonElement je when je.ValueKind == JsonValueKind.False => false,
            _ => false
        };
    }

    public SubmissionResult RunTests(string userCode, Problem problem)
    {
        var result = new SubmissionResult();

        // First, compile the user's code
        var compilationResult = _compiler.Compile(userCode);
        result.Compiled = compilationResult.Success;
        result.CompilationErrors = compilationResult.Errors;

        if (!compilationResult.Success)
        {
            return result;
        }

        // Load the assembly
        var assembly = _compiler.LoadAssembly(compilationResult.AssemblyBytes!);
        if (assembly == null)
        {
            result.CompilationErrors.Add(new CompilationError 
            { 
                Message = "Failed to load compiled assembly",
                Line = 0,
                Column = 0
            });
            return result;
        }

        // Run structure tests
        foreach (var structureTest in problem.StructureTests)
        {
            var testResult = RunStructureTest(assembly, structureTest);
            result.TestResults.Add(testResult);
        }

        // Run behavior tests
        foreach (var testCase in problem.TestCases)
        {
            var testResult = RunBehaviorTest(assembly, userCode, testCase);
            result.TestResults.Add(testResult);
        }

        // Run style analysis (pass structure tests to detect theoretical suggestions)
        result.StyleSuggestions = _styleAnalyzer.Analyze(userCode, problem.ModernPracticeRules, problem.StructureTests);

        return result;
    }

    private TestResult RunStructureTest(Assembly assembly, StructureTest test)
    {
        try
        {
            var type = assembly.GetTypes().FirstOrDefault(t => t.Name == test.TargetType);
            
            if (type == null)
            {
                return new TestResult
                {
                    Success = false,
                    TestName = test.Name,
                    ErrorMessage = $"Type '{test.TargetType}' not found",
                    Type = TestResultType.Structure
                };
            }

            bool success = test.Type switch
            {
                StructureTestType.ClassExists => true,
                StructureTestType.FieldExists => CheckFieldExists(type, test),
                StructureTestType.PropertyExists => CheckPropertyExists(type, test),
                StructureTestType.MethodExists => CheckMethodExists(type, test),
                StructureTestType.ImplementsInterface => CheckImplementsInterface(type, test),
                StructureTestType.InheritsFrom => CheckInheritsFrom(type, test),
                StructureTestType.IsAbstract => type.IsAbstract,
                StructureTestType.IsSealed => type.IsSealed,
                StructureTestType.AccessModifier => CheckAccessModifier(type, test),
                _ => false
            };

            return new TestResult
            {
                Success = success,
                TestName = test.Name,
                ErrorMessage = success ? null : $"Structure test failed: {test.Name}",
                Type = TestResultType.Structure
            };
        }
        catch (Exception ex)
        {
            return new TestResult
            {
                Success = false,
                TestName = test.Name,
                ErrorMessage = $"Error running structure test: {ex.Message}",
                Type = TestResultType.Structure
            };
        }
    }

    private bool CheckFieldExists(Type type, StructureTest test)
    {
        var bindingFlags = BindingFlags.Instance | BindingFlags.Static | 
                          BindingFlags.Public | BindingFlags.NonPublic;
        var field = type.GetField(test.MemberName, bindingFlags);
        
        if (field == null) return false;

        // Check additional assertions
        if (test.Assertions.TryGetValue("IsPrivate", out var isPrivate))
            if (GetBoolAssertion(isPrivate) != field.IsPrivate) return false;

        if (test.Assertions.TryGetValue("IsPublic", out var isPublic))
            if (GetBoolAssertion(isPublic) != field.IsPublic) return false;

        if (test.Assertions.TryGetValue("IsStatic", out var isStatic))
            if (GetBoolAssertion(isStatic) != field.IsStatic) return false;

        return true;
    }

    private bool CheckPropertyExists(Type type, StructureTest test)
    {
        var prop = type.GetProperty(test.MemberName, 
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        
        if (prop == null) return false;

        // Check additional assertions
        if (test.Assertions.TryGetValue("CanRead", out var canRead))
            if (GetBoolAssertion(canRead) != prop.CanRead) return false;

        if (test.Assertions.TryGetValue("CanWrite", out var canWrite))
            if (GetBoolAssertion(canWrite) != prop.CanWrite) return false;

        if (test.Assertions.TryGetValue("IsPublicGetter", out var isPublicGetter))
            if (GetBoolAssertion(isPublicGetter) != (prop.GetMethod?.IsPublic ?? false)) return false;

        if (test.Assertions.TryGetValue("IsPrivateSetter", out var isPrivateSetter))
            if (GetBoolAssertion(isPrivateSetter) != (prop.SetMethod?.IsPrivate ?? false)) return false;

        return true;
    }

    private bool CheckMethodExists(Type type, StructureTest test)
    {
        var method = type.GetMethod(test.MemberName, 
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        
        if (method == null) return false;

        if (test.Assertions.TryGetValue("IsPublic", out var isPublic))
            if (GetBoolAssertion(isPublic) != method.IsPublic) return false;

        if (test.Assertions.TryGetValue("IsVirtual", out var isVirtual))
            if (GetBoolAssertion(isVirtual) != method.IsVirtual) return false;

        if (test.Assertions.TryGetValue("IsAbstract", out var isAbstract))
            if (GetBoolAssertion(isAbstract) != method.IsAbstract) return false;

        if (test.Assertions.TryGetValue("IsOverride", out var isOverride))
        {
            var isActuallyOverride = method.GetBaseDefinition() != method;
            if (GetBoolAssertion(isOverride) != isActuallyOverride) return false;
        }

        return true;
    }

    private bool CheckImplementsInterface(Type type, StructureTest test)
    {
        return type.GetInterfaces().Any(i => i.Name == test.MemberName);
    }

    private bool CheckInheritsFrom(Type type, StructureTest test)
    {
        return type.BaseType?.Name == test.MemberName;
    }

    private bool CheckAccessModifier(Type type, StructureTest test)
    {
        if (test.Assertions.TryGetValue("IsPublic", out var isPublic))
            return GetBoolAssertion(isPublic) == type.IsPublic;

        if (test.Assertions.TryGetValue("IsInternal", out var isInternal))
            return GetBoolAssertion(isInternal) == type.IsNotPublic;

        return true;
    }

    private TestResult RunBehaviorTest(Assembly assembly, string userCode, TestCase testCase)
    {
        try
        {
            // Build test code that wraps user code + assertions
            var testCode = $$"""
                using System;
                using System.Collections.Generic;
                using System.Linq;

                {{userCode}}

                public static class TestRunner
                {
                    public static bool RunTest()
                    {
                        {{testCase.SetupCode}}
                        return {{testCase.AssertCode}};
                    }
                }
                """;

            var compilationResult = _compiler.Compile(testCode);
            if (!compilationResult.Success)
            {
                return new TestResult
                {
                    Success = false,
                    TestName = testCase.Name,
                    ErrorMessage = $"Test compilation failed: {compilationResult.Errors.FirstOrDefault()?.Message}",
                    Type = TestResultType.Behavior
                };
            }

            var testAssembly = _compiler.LoadAssembly(compilationResult.AssemblyBytes!);
            var testRunnerType = testAssembly?.GetType("TestRunner");
            var runTestMethod = testRunnerType?.GetMethod("RunTest");
            
            if (runTestMethod == null)
            {
                return new TestResult
                {
                    Success = false,
                    TestName = testCase.Name,
                    ErrorMessage = "Could not find test runner method",
                    Type = TestResultType.Behavior
                };
            }

            var result = (bool)(runTestMethod.Invoke(null, null) ?? false);

            return new TestResult
            {
                Success = result,
                TestName = testCase.Name,
                ErrorMessage = result ? null : testCase.ExpectedMessage,
                Type = TestResultType.Behavior
            };
        }
        catch (TargetInvocationException ex)
        {
            return new TestResult
            {
                Success = false,
                TestName = testCase.Name,
                ErrorMessage = $"Runtime error: {ex.InnerException?.Message ?? ex.Message}",
                Type = TestResultType.Behavior
            };
        }
        catch (Exception ex)
        {
            return new TestResult
            {
                Success = false,
                TestName = testCase.Name,
                ErrorMessage = $"Error: {ex.Message}",
                Type = TestResultType.Behavior
            };
        }
    }
}
