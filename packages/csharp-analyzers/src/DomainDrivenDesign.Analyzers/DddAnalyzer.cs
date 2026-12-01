using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.CompilerServices;
using DomainDrivenDesign.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DomainDrivenDesign.Analyzers;

/// <summary>
/// Runs the DDD rules over each file. Settings are loaded once per compilation, each file is classified once,
/// and files outside every layer return before anything is bound.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DddAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Reported at the top of each file when a `ddd.*` setting cannot be used.</summary>
    internal static readonly DiagnosticDescriptor ConfigError = new(
        "DDD000",
        "DDD settings cannot be used",
        "{0}",
        Rule.Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A ddd.* key in the analyzer config is unknown or has a value the analyzers cannot use.",
        helpLinkUri: "https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/csharp-analyzers/getting-started.md#troubleshooting");

    private static readonly ConditionalWeakTable<AnalyzerConfigOptions, ConcurrentDictionary<string, SettingsResult>> SettingsCache = new();

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        RuleRegistry.Rules.Select(rule => rule.Descriptor).Prepend(ConfigError).ToImmutableArray();

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            var result = LoadSettings(start.Options.AnalyzerConfigOptionsProvider.GlobalOptions, start.Compilation.AssemblyName);
            if (result.Error is not null)
            {
                start.RegisterSyntaxTreeAction(tree =>
                    tree.ReportDiagnostic(Diagnostic.Create(ConfigError, FileContext.TopOf(tree.Tree), result.Error)));
                return;
            }

            var settings = result.Settings!;
            start.RegisterSemanticModelAction(model => AnalyzeFile(model, settings));
        });
    }

    internal static SettingsResult LoadSettings(AnalyzerConfigOptions options, string? assemblyName)
    {
        var byAssembly = SettingsCache.GetValue(options, _ => new ConcurrentDictionary<string, SettingsResult>());
        return byAssembly.GetOrAdd(assemblyName ?? "", name =>
        {
            try
            {
                return new SettingsResult(Settings.Load(options, name, RuleRegistry.Rules), null);
            }
            catch (ConfigException error)
            {
                return new SettingsResult(null, error.Message);
            }
        });
    }

    private static void AnalyzeFile(SemanticModelAnalysisContext analysis, Settings settings)
    {
        var info = Layers.ClassifyFile(analysis.SemanticModel.SyntaxTree.FilePath, settings);
        if (info is null)
        {
            return;
        }

        var file = new FileContext(analysis.SemanticModel, info, settings, analysis.ReportDiagnostic, analysis.CancellationToken);
        foreach (var rule in RuleRegistry.Rules)
        {
            rule.Check(file, settings.OptionsFor(rule));
        }
    }

    internal sealed class SettingsResult(Settings? settings, string? error)
    {
        public Settings? Settings { get; } = settings;

        public string? Error { get; } = error;
    }
}
