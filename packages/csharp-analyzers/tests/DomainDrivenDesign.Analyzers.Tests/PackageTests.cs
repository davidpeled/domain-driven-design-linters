using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DomainDrivenDesign.Analyzers.Rules;
using Xunit;

namespace DomainDrivenDesign.Analyzers.Tests;

/// <summary>Every rule is registered once, documented, tested and listed, with the same name and code as the other plugins.</summary>
public partial class PackageTests
{
    [GeneratedRegex(@"^\| (DDD\d{3}) \| \[([a-z-]+)\]", RegexOptions.Multiline)]
    private static partial Regex ReadmeRow();

    [Fact]
    public void Codes_and_names_are_unique_and_ordered()
    {
        var codes = RuleRegistry.Rules.Select(rule => rule.Code);
        Assert.Equal(Enumerable.Range(1, RuleRegistry.Rules.Count).Select(index => $"DDD{index:000}"), codes);
        Assert.Equal(RuleRegistry.Rules.Count, RuleRegistry.Rules.Select(rule => rule.Name).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void The_analyzer_supports_every_rule_and_the_settings_code()
    {
        var supported = new DddAnalyzer().SupportedDiagnostics.Select(descriptor => descriptor.Id);
        Assert.Equal(RuleRegistry.Rules.Select(rule => rule.Code).Prepend("DDD000"), supported);
    }

    [Fact]
    public void The_eslint_and_python_plugins_have_the_same_rules()
    {
        var names = RuleRegistry.Rules.Select(rule => rule.Name).Order(StringComparer.Ordinal).ToArray();
        var eslint = Directory.EnumerateFiles(Repo.PathTo("docs", "eslint-plugin", "rules"), "*.md")
            .Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal);
        Assert.Equal(names, eslint);

        foreach (var rule in RuleRegistry.Rules)
        {
            var python = File.ReadLines(Repo.PathTo("docs", "python-plugin", "rules", rule.Name + ".md")).First();
            Assert.Equal($"# {rule.Code} {rule.Name}", python);
        }
    }

    [Fact]
    public void Every_rule_has_a_doc_and_tests()
    {
        foreach (var rule in RuleRegistry.Rules)
        {
            var doc = Repo.PathTo("docs", "csharp-analyzers", "rules", rule.Name + ".md");
            Assert.True(File.Exists(doc), $"missing {doc}");
            Assert.Equal($"# {rule.Code} {rule.Name}", File.ReadLines(doc).First());
            Assert.EndsWith(rule.Name + ".md", rule.Descriptor.HelpLinkUri, StringComparison.Ordinal);

            var tests = Repo.PathTo("packages", "csharp-analyzers", "tests", "DomainDrivenDesign.Analyzers.Tests", "Rules", rule.GetType().Name + "Tests.cs");
            Assert.True(File.Exists(tests), $"missing {tests}");
        }
    }

    [Fact]
    public void The_readme_lists_every_rule()
    {
        var readme = File.ReadAllText(Repo.PathTo("packages", "csharp-analyzers", "README.md"));
        var listed = ReadmeRow().Matches(readme).Select(match => (match.Groups[1].Value, match.Groups[2].Value));
        Assert.Equal(RuleRegistry.Rules.Select(rule => (rule.Code, rule.Name)), listed);
    }
}
