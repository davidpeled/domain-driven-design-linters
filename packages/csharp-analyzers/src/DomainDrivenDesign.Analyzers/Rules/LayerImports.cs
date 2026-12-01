using System;
using System.Collections.Generic;
using System.Linq;

namespace DomainDrivenDesign.Analyzers.Rules;

/// <summary>DDD003 layer-imports: dependencies point inward, toward the domain.</summary>
internal sealed class LayerImports() : Rule(
    "DDD003",
    "layer-imports",
    "Dependency points outward",
    "Enforce the dependency direction between layers: dependencies point inward.")
{
    /// <summary>Layer name to the layers (or `layer/folder`) it may depend on. Missing layers are not checked.</summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> DefaultAllow =
        new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            ["domain"] = ["domain"],
            ["application"] = ["application", "domain"],
            ["infrastructure"] = ["infrastructure", "domain", "application/interfaces"],
            ["presentation"] = ["presentation", "application", "domain"],
        };

    public override IReadOnlyDictionary<string, OptionSpec> Options { get; } =
        new Dictionary<string, OptionSpec>(StringComparer.Ordinal) { ["allow"] = new(OptionType.Map) };

    public static bool IsAllowed(FileInfo target, IEnumerable<string> entries)
    {
        foreach (var entry in entries)
        {
            var parts = entry.Split('/');
            if (!string.Equals(parts[0], target.Layer.Name, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var matches = true;
            for (var index = 1; index < parts.Length; index++)
            {
                if (index - 1 >= target.Folders.Count || Names.Normalize(target.Folders[index - 1]) != Names.Normalize(parts[index]))
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                return true;
            }
        }

        return false;
    }

    public override void Check(FileContext context, RuleOptions options)
    {
        var layer = context.Info.Layer;
        var overrides = options.Map("allow");
        if (!overrides.TryGetValue(layer.Name, out var entries) && !DefaultAllow.TryGetValue(layer.Name, out entries))
        {
            return;
        }

        var reported = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dependency in context.Dependencies)
        {
            var target = dependency.Target;
            if (target is null || IsAllowed(target, entries))
            {
                continue;
            }

            if (dependency.ImportedVia is not null && reported.Contains(dependency.ImportedVia))
            {
                continue;
            }

            if (dependency.IsUsing && dependency.Type is null)
            {
                reported.Add(dependency.Namespace);
            }

            var to = string.Join("/", new[] { target.Layer.Folder }.Concat(target.Folders.Take(1)));
            context.Report(
                this,
                dependency.Node,
                $"{layer.Folder}/ must not depend on {to}/ ({dependency.Name}). " +
                $"{layer.Folder}/ may depend on: {string.Join(", ", entries)}. " +
                "Dependencies point inward; depend on a port instead.");
        }
    }
}
