using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace DomainDrivenDesign.Analyzers;

internal enum OptionType
{
    /// <summary>A comma-separated list.</summary>
    List,

    /// <summary>A list per key: `ddd.rules.layer-imports.allow.domain = domain`.</summary>
    Map,
}

/// <summary>An option a rule accepts, with its default as written in a `.globalconfig`.</summary>
internal sealed class OptionSpec(OptionType type, string defaultValue = "")
{
    public OptionType Type { get; } = type;

    public string Default { get; } = defaultValue;
}

/// <summary>A rule's options: its defaults overridden by `ddd.rules.&lt;rule&gt;.&lt;option&gt;`.</summary>
internal sealed class RuleOptions
{
    private readonly Dictionary<string, IReadOnlyList<string>> _lists = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, IReadOnlyList<string>>> _maps = new(StringComparer.Ordinal);

    public IReadOnlyList<string> List(string name) => _lists[name];

    public IReadOnlyDictionary<string, IReadOnlyList<string>> Map(string name) => _maps[name];

    /// <exception cref="ConfigException">An option is unknown or has a value of the wrong type.</exception>
    public static RuleOptions Resolve(Rule rule, IReadOnlyDictionary<string, string> given)
    {
        var options = new RuleOptions();
        foreach (var pair in rule.Options)
        {
            switch (pair.Value.Type)
            {
                case OptionType.List:
                    options._lists[pair.Key] = Settings.ParseList(pair.Value.Default);
                    break;
                default:
                    options._maps[pair.Key] = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
                    break;
            }
        }

        foreach (var pair in given)
        {
            var key = $"ddd.rules.{rule.Name}.{pair.Key}";
            var dot = pair.Key.IndexOf('.');
            var name = dot < 0 ? pair.Key : pair.Key.Substring(0, dot);
            if (!rule.Options.TryGetValue(name, out var spec))
            {
                var allowed = rule.Options.Count == 0 ? "none" : string.Join(", ", rule.Options.Keys);
                throw new ConfigException($"{key} is not an option of {rule.Name}. Options: {allowed}.");
            }

            if (spec.Type == OptionType.Map)
            {
                if (dot < 0 || dot == pair.Key.Length - 1)
                {
                    throw new ConfigException($"{key} needs a key, as in ddd.rules.{rule.Name}.{name}.<key>.");
                }

                options._maps[name][pair.Key.Substring(dot + 1)] = Settings.ParseList(pair.Value);
            }
            else if (dot >= 0)
            {
                throw new ConfigException($"{key} is not an option of {rule.Name}. Options: {string.Join(", ", rule.Options.Keys)}.");
            }
            else
            {
                options._lists[name] = Settings.ParseList(pair.Value);
            }
        }

        return options;
    }
}

/// <summary>One rule: its code, name, message and check.</summary>
internal abstract class Rule
{
    public const string Category = "DomainDrivenDesign";
    private const string DocsUrl = "https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/csharp-analyzers/rules/";

    protected Rule(string code, string name, string title, string description)
    {
        Code = code;
        Name = name;
        Descriptor = new DiagnosticDescriptor(
            code,
            title,
            "{0}",
            Category,
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: description,
            helpLinkUri: DocsUrl + name + ".md");
    }

    public string Code { get; }

    /// <summary>The kebab-case name shared with the ESLint and Python plugins.</summary>
    public string Name { get; }

    public DiagnosticDescriptor Descriptor { get; }

    public virtual IReadOnlyDictionary<string, OptionSpec> Options { get; } = new Dictionary<string, OptionSpec>();

    public abstract void Check(FileContext context, RuleOptions options);

    protected static HashSet<string> NormalizedSet(IEnumerable<string> values) =>
        new(values.Select(Names.Normalize), StringComparer.Ordinal);
}
