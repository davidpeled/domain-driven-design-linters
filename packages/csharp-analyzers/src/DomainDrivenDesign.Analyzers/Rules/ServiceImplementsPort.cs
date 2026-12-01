using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DomainDrivenDesign.Analyzers.Rules;

/// <summary>DDD005 service-implements-port: implementations implement a port from an Interfaces/ folder.</summary>
internal sealed class ServiceImplementsPort() : Rule(
    "DDD005",
    "service-implements-port",
    "Implementation without a port",
    "Require service, repository, adapter, gateway, resolver and strategy classes to implement a port from an Interfaces/ folder.")
{
    public const string DefaultPortKinds = "Service, Repository, Adapter, Gateway, Resolver, Strategy";

    public override IReadOnlyDictionary<string, OptionSpec> Options { get; } =
        new Dictionary<string, OptionSpec>(StringComparer.Ordinal)
        {
            ["kinds"] = new(OptionType.List, DefaultPortKinds),
            ["port_folders"] = new(OptionType.List, "Interfaces"),
            ["port_kinds"] = new(OptionType.List, "Interface"),
        };

    public override void Check(FileContext context, RuleOptions options)
    {
        var kind = context.Info.NormalizedKind;
        if (kind is null || !NormalizedSet(options.List("kinds")).Contains(kind))
        {
            return;
        }

        var portFolders = options.List("port_folders");
        var portKinds = options.List("port_kinds");
        var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var declaration in TopLevelTypes(context.Root))
        {
            if (declaration is InterfaceDeclarationSyntax ||
                declaration.Modifiers.Any(SyntaxKind.AbstractKeyword) ||
                context.Model.GetDeclaredSymbol(declaration, context.CancellationToken) is not { } type ||
                !seen.Add(type))
            {
                continue;
            }

            if (Supertypes(type).Any(super => context.Classify(super) is { } info && Layers.IsPortFile(info, portFolders, portKinds)))
            {
                continue;
            }

            var bases = declaration.BaseList?.Types.Select(item => item.Type.ToString()).ToArray() ?? [];
            context.Report(
                this,
                declaration.Identifier,
                bases.Length == 0
                    ? $"{type.Name} must implement a port (an interface from an Interfaces/ folder) so callers and the " +
                      "composition root depend on the abstraction, not on this class."
                    : $"{type.Name} implements {string.Join(", ", bases)}, but none of them is a port from an " +
                      "Interfaces/ folder. Move the port there and implement it.");
        }
    }

    /// <summary>Classes, records and structs declared at namespace level (nested types are part of their parent).</summary>
    public static IEnumerable<TypeDeclarationSyntax> TopLevelTypes(CompilationUnitSyntax root) =>
        root.DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
            .OfType<TypeDeclarationSyntax>();

    private static IEnumerable<INamedTypeSymbol> Supertypes(INamedTypeSymbol type)
    {
        foreach (var item in type.AllInterfaces)
        {
            yield return item.OriginalDefinition;
        }

        for (var current = type.BaseType; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            if (current.IsAbstract)
            {
                yield return current.OriginalDefinition;
            }
        }
    }
}
