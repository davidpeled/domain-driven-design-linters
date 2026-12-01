using System;
using System.Collections.Generic;
using System.Linq;

namespace DomainDrivenDesign.Analyzers.Rules;

/// <summary>DDD004 no-framework-in-domain: the domain depends only on an allow-list of namespaces.</summary>
internal sealed class NoFrameworkInDomain() : Rule(
    "DDD004",
    "no-framework-in-domain",
    "Framework in the domain",
    "Keep the domain framework-free: no packages or I/O namespaces except an allow-list.")
{
    /// <summary>Pure parts of the base class library a C# domain cannot do without.</summary>
    public const string DefaultStdlib =
        "System, System.Collections.Generic, System.Collections.Immutable, System.Collections.ObjectModel, " +
        "System.Collections.Frozen, System.Linq, System.Text, System.Text.RegularExpressions, System.Globalization, " +
        "System.Numerics, System.Diagnostics.CodeAnalysis, System.Threading.Tasks, System.Threading.CancellationToken";

    /// <summary>Ambient I/O and runtime types that live in the allowed `System` namespace.</summary>
    public const string DefaultDeny =
        "System.Console, System.Environment, System.AppContext, System.AppDomain, System.GC, System.Random";

    public override IReadOnlyDictionary<string, OptionSpec> Options { get; } =
        new Dictionary<string, OptionSpec>(StringComparer.Ordinal)
        {
            ["layers"] = new(OptionType.List, "domain"),
            ["allow"] = new(OptionType.List),
            ["stdlib"] = new(OptionType.List, DefaultStdlib),
            ["allow_stdlib"] = new(OptionType.List),
            ["deny"] = new(OptionType.List, DefaultDeny),
        };

    /// <summary>
    /// An entry is a namespace (its types), `Namespace.*` (it and every namespace below) or a full type name.
    /// A namespace `using` is allowed when an entry allows the namespace or names a type directly in it.
    /// </summary>
    public static bool Matches(string ns, string? typeName, IEnumerable<string> entries)
    {
        foreach (var entry in entries)
        {
            if (entry.EndsWith(".*", StringComparison.Ordinal))
            {
                var prefix = entry.Substring(0, entry.Length - 2);
                if (ns == prefix || ns.StartsWith(prefix + ".", StringComparison.Ordinal))
                {
                    return true;
                }
            }
            else if (ns == entry || (typeName is not null && typeName == entry))
            {
                return true;
            }
            else if (typeName is null && entry.StartsWith(ns + ".", StringComparison.Ordinal) && entry.IndexOf('.', ns.Length + 1) < 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool Denied(string ns, string? typeName, IEnumerable<string> entries)
    {
        foreach (var entry in entries)
        {
            if (entry.EndsWith(".*", StringComparison.Ordinal))
            {
                var prefix = entry.Substring(0, entry.Length - 2);
                if (ns == prefix || ns.StartsWith(prefix + ".", StringComparison.Ordinal))
                {
                    return true;
                }
            }
            else if (typeName is not null ? typeName == entry : ns == entry)
            {
                return true;
            }
        }

        return false;
    }

    public override void Check(FileContext context, RuleOptions options)
    {
        var layer = context.Info.Layer;
        if (!options.List("layers").Contains(layer.Name, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        var allowed = options.List("allow").Concat(options.List("stdlib")).Concat(options.List("allow_stdlib")).ToArray();
        var denied = options.List("deny");
        var reported = new HashSet<string>(StringComparer.Ordinal);
        foreach (var dependency in context.Dependencies)
        {
            if (dependency.FirstParty)
            {
                continue;
            }

            var typeName = dependency.Type is null ? null : dependency.Name;
            if (Matches(dependency.Namespace, typeName, allowed) && !Denied(dependency.Namespace, typeName, denied))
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

            var what = dependency.Type is null ? "namespace" : "type";
            context.Report(
                this,
                dependency.Node,
                $"{layer.Folder}/ is framework-free: {what} \"{dependency.Name}\" is not on its allow-list. " +
                $"Define a port in {layer.Folder}/Interfaces/ and implement it in infrastructure, or add it to " +
                "ddd.rules.no-framework-in-domain.allow if it is a pure library.");
        }
    }
}
