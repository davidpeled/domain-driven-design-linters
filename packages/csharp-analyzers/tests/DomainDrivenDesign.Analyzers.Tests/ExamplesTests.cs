using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DomainDrivenDesign.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Xunit;

namespace DomainDrivenDesign.Analyzers.Tests;

/// <summary>The example service passes every rule; each violation file reports exactly its `expect` codes.</summary>
public partial class ExamplesTests
{
    private static readonly string Examples = Repo.PathTo("examples", "csharp");
    private static readonly Lazy<IReadOnlyList<Diagnostic>> Service = new(() => AnalyzeProject("ordering-service"));
    private static readonly Lazy<IReadOnlyList<Diagnostic>> Violations = new(() => AnalyzeProject("ordering-service-violations"));

    [GeneratedRegex(@"^// expect: (.+)$", RegexOptions.Multiline)]
    private static partial Regex ExpectPattern();

    private static IEnumerable<string> SourceFiles(string project)
    {
        var folder = Path.Combine(Examples, project);
        return Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) &&
                           !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .OrderBy(path => path, StringComparer.Ordinal);
    }

    private static IReadOnlyList<Diagnostic> AnalyzeProject(string project)
    {
        var folder = Path.Combine(Examples, project) + Path.DirectorySeparatorChar;
        var files = SourceFiles(project).Select(path => (path, File.ReadAllText(path)));
        return Analyze.Files(files, projectDir: folder);
    }

    private static string[] Expected(string path) =>
        ExpectPattern().Matches(File.ReadAllText(path))
            .SelectMany(match => match.Groups[1].Value.Split(','))
            .Select(code => code.Trim())
            .Order(StringComparer.Ordinal)
            .ToArray();

    public static TheoryData<string> ViolationFiles()
    {
        var data = new TheoryData<string>();
        foreach (var path in SourceFiles("ordering-service-violations").Where(path => Expected(path).Length > 0))
        {
            data.Add(Path.GetRelativePath(Path.Combine(Examples, "ordering-service-violations"), path));
        }

        return data;
    }

    [Fact]
    public void The_service_passes_every_rule()
    {
        Assert.True(SourceFiles("ordering-service").Count() > 20);
        var problems = Service.Value.Select(problem => $"{problem.Location.SourceTree?.FilePath}: {problem.Id} {problem.GetMessage()}");
        Assert.Empty(problems);
    }

    [Fact]
    public void Violations_cover_every_rule()
    {
        var covered = SourceFiles("ordering-service-violations").SelectMany(Expected).ToHashSet(StringComparer.Ordinal);
        Assert.Equal(RuleRegistry.Rules.Select(rule => rule.Code).Order(StringComparer.Ordinal), covered.Order(StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(ViolationFiles))]
    public void Violation_reports_exactly_its_expected_codes(string relativePath)
    {
        var path = Path.Combine(Examples, "ordering-service-violations", relativePath);
        var codes = Violations.Value
            .Where(problem => problem.Location.SourceTree?.FilePath == path)
            .Select(problem => problem.Id)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);
        Assert.Equal(Expected(path), codes);
    }

    [Fact]
    public void Files_without_an_expect_comment_report_nothing()
    {
        var clean = SourceFiles("ordering-service-violations").Where(path => Expected(path).Length == 0).ToHashSet(StringComparer.Ordinal);
        Assert.NotEmpty(clean);
        Assert.DoesNotContain(Violations.Value, problem => clean.Contains(problem.Location.SourceTree?.FilePath ?? ""));
    }
}
