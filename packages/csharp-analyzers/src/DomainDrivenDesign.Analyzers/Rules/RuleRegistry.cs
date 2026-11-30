using System.Collections.Generic;

namespace DomainDrivenDesign.Analyzers.Rules;

/// <summary>The rule registry. Codes never change meaning and are never reused.</summary>
internal static class RuleRegistry
{
    public static IReadOnlyList<Rule> Rules { get; } =
    [
        new FileInCorrectLayer(),
        new AllowedLayerSubfolders(),
        new LayerImports(),
        new NoFrameworkInDomain(),
        new ServiceImplementsPort(),
        new DependOnPorts(),
        new PortsTypesOnly(),
        new NoLayerBarrels(),
    ];
}
