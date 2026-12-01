using System;
using System.Collections.Generic;
using System.Linq;

namespace DomainDrivenDesign.Analyzers.Rules;

/// <summary>DDD006 depend-on-ports: application and presentation depend on ports, not implementations.</summary>
internal sealed class DependOnPorts() : Rule(
    "DDD006",
    "depend-on-ports",
    "Dependency on an implementation",
    "Require application and presentation code to depend on ports, not on concrete services, repositories or adapters.")
{
    public override IReadOnlyDictionary<string, OptionSpec> Options { get; } =
        new Dictionary<string, OptionSpec>(StringComparer.Ordinal)
        {
            ["layers"] = new(OptionType.List, "application, presentation"),
            ["kinds"] = new(OptionType.List, ServiceImplementsPort.DefaultPortKinds),
        };

    public override void Check(FileContext context, RuleOptions options)
    {
        if (!options.List("layers").Contains(context.Info.Layer.Name, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        var kinds = NormalizedSet(options.List("kinds"));
        foreach (var dependency in context.Dependencies)
        {
            var target = dependency.Target;
            if (target?.NormalizedKind is null || !kinds.Contains(target.NormalizedKind) || !dependency.IsConcrete)
            {
                continue;
            }

            context.Report(
                this,
                dependency.Node,
                $"Depend on the port, not the concrete {target.Kind} {dependency.Type!.Name} ({dependency.Name}). " +
                "Use its interface from an Interfaces/ folder and let the composition root inject the implementation.");
        }
    }
}
