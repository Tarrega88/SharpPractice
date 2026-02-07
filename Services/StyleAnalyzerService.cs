using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SharpPractice.Models;

namespace SharpPractice.Services;

/// <summary>
/// Analyzes user code for modern C# practices and style improvements
/// </summary>
public class StyleAnalyzerService
{
    /// <summary>
    /// Run all style checks on user code
    /// </summary>
    public List<StyleSuggestion> Analyze(
        string sourceCode, 
        List<ModernPracticeRule>? problemSpecificRules = null,
        List<StructureTest>? structureTests = null)
    {
        var suggestions = new List<StyleSuggestion>();

        // Parse the syntax tree
        var tree = CSharpSyntaxTree.ParseText(sourceCode);
        var root = tree.GetRoot();

        // Run global syntax-based checks
        suggestions.AddRange(CheckUnnecessaryThis(root));
        suggestions.AddRange(CheckGetMethodsAsProperties(root));
        suggestions.AddRange(CheckExpressionBodyOpportunities(root));
        suggestions.AddRange(CheckMutableProperties(root));
        suggestions.AddRange(CheckVarUsage(root));
        suggestions.AddRange(CheckStringConcatenation(root, sourceCode));

        // Run problem-specific rules
        if (problemSpecificRules != null)
        {
            foreach (var rule in problemSpecificRules)
            {
                suggestions.AddRange(ApplyRule(sourceCode, tree, rule));
            }
        }

        // Mark suggestions that conflict with problem requirements as theoretical
        if (structureTests != null)
        {
            MarkTheoreticalSuggestions(suggestions, structureTests);
        }

        // Deduplicate by message + line
        return suggestions
            .GroupBy(s => (s.Title, s.Line))
            .Select(g => g.First())
            .OrderBy(s => s.Line ?? int.MaxValue)
            .ToList();
    }
    
    /// <summary>
    /// Marks suggestions as theoretical if they conflict with required problem structure
    /// </summary>
    private void MarkTheoreticalSuggestions(List<StyleSuggestion> suggestions, List<StructureTest> structureTests)
    {
        // Get required method names from structure tests
        var requiredMethods = structureTests
            .Where(t => t.Type == StructureTestType.MethodExists)
            .Select(t => t.MemberName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        
        // Get required property names from structure tests  
        var requiredProperties = structureTests
            .Where(t => t.Type == StructureTestType.PropertyExists)
            .Select(t => t.MemberName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var suggestion in suggestions)
        {
            // Check "Get method could be property" suggestions
            if (suggestion.Title == "Prefer property over Get method")
            {
                // Extract method name from message like "'GetArea()' could be a property 'Area'"
                var match = Regex.Match(suggestion.Message, @"'(\w+)\(\)'");
                if (match.Success)
                {
                    var methodName = match.Groups[1].Value;
                    if (requiredMethods.Contains(methodName))
                    {
                        suggestion.IsTheoretical = true;
                        suggestion.TheoreticalReason = $"This problem requires the {methodName}() method";
                    }
                }
            }
            
            // Check "Use expression body" suggestions for required methods
            if (suggestion.Title == "Use expression body")
            {
                var match = Regex.Match(suggestion.Message, @"'(\w+)' has a single return");
                if (match.Success)
                {
                    var memberName = match.Groups[1].Value;
                    // This one is still actionable - expression body doesn't change the member type
                    // So we don't mark it as theoretical
                }
            }
        }
    }

    /// <summary>
    /// Check for unnecessary 'this.' prefix
    /// </summary>
    private IEnumerable<StyleSuggestion> CheckUnnecessaryThis(SyntaxNode root)
    {
        var thisExpressions = root.DescendantNodes()
            .OfType<MemberAccessExpressionSyntax>()
            .Where(m => m.Expression is ThisExpressionSyntax);

        foreach (var expr in thisExpressions)
        {
            var line = expr.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            yield return new StyleSuggestion
            {
                Title = "Unnecessary 'this.'",
                Message = $"'this.{expr.Name}' can be simplified to '{expr.Name}'",
                BetterWay = "In C#, 'this.' is typically omitted unless needed to disambiguate from a parameter with the same name.",
                Line = line,
                Severity = SuggestionSeverity.Suggestion,
                Category = "Style"
            };
        }
    }

    /// <summary>
    /// Check for Get* methods that could be properties
    /// </summary>
    private IEnumerable<StyleSuggestion> CheckGetMethodsAsProperties(SyntaxNode root)
    {
        var getMethods = root.DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .Where(m => m.Identifier.Text.StartsWith("Get") &&
                       m.ParameterList.Parameters.Count == 0 &&
                       m.ReturnType.ToString() != "void");

        foreach (var method in getMethods)
        {
            var line = method.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            var propertyName = method.Identifier.Text.Substring(3); // Remove "Get"
            
            yield return new StyleSuggestion
            {
                Title = "Prefer property over Get method",
                Message = $"'{method.Identifier.Text}()' could be a property '{propertyName}'",
                BetterWay = $"Use 'public {method.ReturnType} {propertyName} => ...;' for simple computed values.",
                Line = line,
                Severity = SuggestionSeverity.Suggestion,
                Category = "Modern C#"
            };
        }
    }

    /// <summary>
    /// Check for single-statement methods/properties that could use expression body
    /// </summary>
    private IEnumerable<StyleSuggestion> CheckExpressionBodyOpportunities(SyntaxNode root)
    {
        // Check methods with single return statement
        var methods = root.DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .Where(m => m.Body != null &&
                       m.Body.Statements.Count == 1 &&
                       m.Body.Statements[0] is ReturnStatementSyntax);

        foreach (var method in methods)
        {
            var returnStmt = (ReturnStatementSyntax)method.Body!.Statements[0];
            var line = method.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

            yield return new StyleSuggestion
            {
                Title = "Use expression body",
                Message = $"'{method.Identifier.Text}' has a single return and could use expression body syntax",
                BetterWay = $"public {method.ReturnType} {method.Identifier.Text}() => {returnStmt.Expression};",
                Line = line,
                Severity = SuggestionSeverity.Info,
                Category = "Modern C#"
            };
        }

        // Check properties with single return in getter
        var properties = root.DescendantNodes()
            .OfType<PropertyDeclarationSyntax>()
            .Where(p => p.AccessorList != null &&
                       p.AccessorList.Accessors.Count == 1 &&
                       p.AccessorList.Accessors[0].Kind() == SyntaxKind.GetAccessorDeclaration &&
                       p.AccessorList.Accessors[0].Body?.Statements.Count == 1 &&
                       p.AccessorList.Accessors[0].Body?.Statements[0] is ReturnStatementSyntax);

        foreach (var prop in properties)
        {
            var getter = prop.AccessorList!.Accessors[0];
            var returnStmt = (ReturnStatementSyntax)getter.Body!.Statements[0];
            var line = prop.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

            yield return new StyleSuggestion
            {
                Title = "Use expression-bodied property",
                Message = $"Property '{prop.Identifier.Text}' could use expression body",
                BetterWay = $"public {prop.Type} {prop.Identifier.Text} => {returnStmt.Expression};",
                Line = line,
                Severity = SuggestionSeverity.Info,
                Category = "Modern C#"
            };
        }
    }

    /// <summary>
    /// Check for properties that are mutable but could be immutable
    /// </summary>
    private IEnumerable<StyleSuggestion> CheckMutableProperties(SyntaxNode root)
    {
        // Find classes with constructors that set all properties
        var classes = root.DescendantNodes().OfType<ClassDeclarationSyntax>();

        foreach (var classDecl in classes)
        {
            var properties = classDecl.Members
                .OfType<PropertyDeclarationSyntax>()
                .Where(p => p.AccessorList?.Accessors.Any(a => 
                    a.Kind() == SyntaxKind.SetAccessorDeclaration && 
                    a.Modifiers.Count == 0) == true) // public setter
                .ToList();

            var constructors = classDecl.Members.OfType<ConstructorDeclarationSyntax>().ToList();

            // If there's a constructor and mutable properties, suggest immutability
            if (constructors.Count > 0 && properties.Count > 0 && properties.Count <= 4)
            {
                // Only suggest if it looks like a simple data class
                var methodCount = classDecl.Members.OfType<MethodDeclarationSyntax>().Count();
                if (methodCount <= 2)
                {
                    var line = classDecl.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    var propNames = string.Join(", ", properties.Select(p => p.Identifier.Text));

                    yield return new StyleSuggestion
                    {
                        Title = "Consider immutability",
                        Message = $"Properties ({propNames}) have public setters but are set in constructor",
                        BetterWay = "Use '{ get; }' (read-only) or '{ get; init; }' for safer immutable design.",
                        Line = line,
                        Severity = SuggestionSeverity.Info,
                        Category = "Design"
                    };
                }
            }
        }
    }

    /// <summary>
    /// Check for explicit types where 'var' could be used (or vice versa for clarity)
    /// </summary>
    private IEnumerable<StyleSuggestion> CheckVarUsage(SyntaxNode root)
    {
        var declarations = root.DescendantNodes()
            .OfType<LocalDeclarationStatementSyntax>()
            .Where(d => d.Declaration.Type is not IdentifierNameSyntax { Identifier.Text: "var" });

        foreach (var decl in declarations)
        {
            // Check if the right-hand side makes the type obvious (new X(), literal, etc.)
            foreach (var variable in decl.Declaration.Variables)
            {
                if (variable.Initializer?.Value is ObjectCreationExpressionSyntax objCreation)
                {
                    var typeName = decl.Declaration.Type.ToString();
                    var createdType = objCreation.Type.ToString();

                    if (typeName == createdType)
                    {
                        var line = decl.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                        yield return new StyleSuggestion
                        {
                            Title = "Consider using 'var'",
                            Message = $"Type '{typeName}' is repeated - 'var' would be cleaner",
                            BetterWay = $"var {variable.Identifier} = new {createdType}(...);",
                            Line = line,
                            Severity = SuggestionSeverity.Info,
                            Category = "Style"
                        };
                    }
                }
            }
        }
    }

    /// <summary>
    /// Check for string concatenation that could use interpolation
    /// </summary>
    private IEnumerable<StyleSuggestion> CheckStringConcatenation(SyntaxNode root, string sourceCode)
    {
        var binaryExpressions = root.DescendantNodes()
            .OfType<BinaryExpressionSyntax>()
            .Where(b => b.IsKind(SyntaxKind.AddExpression) &&
                       (b.Left is LiteralExpressionSyntax { Token.Value: string } ||
                        b.Right is LiteralExpressionSyntax { Token.Value: string }));

        foreach (var expr in binaryExpressions)
        {
            // Skip if already inside an interpolated string
            if (expr.Ancestors().OfType<InterpolatedStringExpressionSyntax>().Any())
                continue;

            var line = expr.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

            yield return new StyleSuggestion
            {
                Title = "Use string interpolation",
                Message = "String concatenation with '+' can be replaced with $\"...{variable}...\"",
                BetterWay = "Use $\"{value}\" instead of \"\" + value for cleaner string building.",
                Line = line,
                Severity = SuggestionSeverity.Suggestion,
                Category = "Modern C#"
            };
        }
    }

    /// <summary>
    /// Apply a problem-specific rule
    /// </summary>
    private IEnumerable<StyleSuggestion> ApplyRule(string sourceCode, SyntaxTree tree, ModernPracticeRule rule)
    {
        switch (rule.Type)
        {
            case ModernPracticeRuleType.Regex:
                return ApplyRegexRule(sourceCode, rule);

            case ModernPracticeRuleType.SyntaxPattern:
                return ApplySyntaxPatternRule(tree, rule);

            default:
                return Enumerable.Empty<StyleSuggestion>();
        }
    }

    private IEnumerable<StyleSuggestion> ApplyRegexRule(string sourceCode, ModernPracticeRule rule)
    {
        var regex = new Regex(rule.Pattern, RegexOptions.Multiline);
        var matches = regex.Matches(sourceCode);

        foreach (Match match in matches)
        {
            // Calculate line number
            var line = sourceCode.Substring(0, match.Index).Count(c => c == '\n') + 1;

            yield return new StyleSuggestion
            {
                Title = rule.Title,
                Message = rule.Message,
                BetterWay = rule.BetterWay,
                Line = line,
                Severity = rule.Severity,
                Category = "Problem-Specific"
            };
        }
    }

    private IEnumerable<StyleSuggestion> ApplySyntaxPatternRule(SyntaxTree tree, ModernPracticeRule rule)
    {
        // Extensible: add specific syntax pattern checks here
        // For now, just return empty - can be expanded later
        return Enumerable.Empty<StyleSuggestion>();
    }
}
