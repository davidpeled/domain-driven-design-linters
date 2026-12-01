using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DomainDrivenDesign.Analyzers.Rules;

/// <summary>DDD008 no-layer-barrels: no `global using` directives in files inside a layer.</summary>
internal sealed class NoLayerBarrels() : Rule(
    "DDD008",
    "no-layer-barrels",
    "Global using inside a layer",
    "Disallow global using directives in files inside a layer: they re-export namespaces to the whole project.")
{
    public override void Check(FileContext context, RuleOptions options)
    {
        foreach (var directive in context.Root.Usings)
        {
            if (directive.GlobalKeyword.IsKind(SyntaxKind.None))
            {
                continue;
            }

            var written = directive.ToString().Trim();
            context.Report(
                this,
                directive,
                $"A global using in a layer hides which layer a type comes from, like a barrel file. Remove " +
                $"\"{written}\" from {context.Info.DisplayPath} and add a using directive to the files that need it.");
        }
    }
}
