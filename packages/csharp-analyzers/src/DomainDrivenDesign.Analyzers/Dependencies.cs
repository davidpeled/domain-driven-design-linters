using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DomainDrivenDesign.Analyzers;

/// <summary>Something a file depends on: a `using` directive, or a type it names.</summary>
internal sealed class Dependency(
    SyntaxNode node,
    string name,
    string ns,
    INamedTypeSymbol? type,
    bool isUsing,
    bool firstParty,
    FileInfo? target,
    string? importedVia)
{
    /// <summary>Where to report: the `using` directive, or the first name that refers to the type.</summary>
    public SyntaxNode Node { get; } = node;

    /// <summary>The namespace or the full type name (`Ordering.Domain.Model.Order`).</summary>
    public string Name { get; } = name;

    /// <summary>The namespace itself for a namespace `using`, the containing namespace for a type.</summary>
    public string Namespace { get; } = ns;

    /// <summary>The type, or null for a namespace or a name the compiler could not resolve.</summary>
    public INamedTypeSymbol? Type { get; } = type;

    public bool IsUsing { get; } = isUsing;

    /// <summary>Declared in this project, or in a namespace whose first segment is first-party.</summary>
    public bool FirstParty { get; } = firstParty;

    /// <summary>Where the target sits in the layer layout, if it is first-party and in a layer.</summary>
    public FileInfo? Target { get; } = target;

    /// <summary>For a type: the namespace a non-global `using` of this file imports it through, if any.</summary>
    public string? ImportedVia { get; } = importedVia;

    /// <summary>A concrete class or struct: not an interface, not abstract.</summary>
    public bool IsConcrete => Type is { TypeKind: TypeKind.Class or TypeKind.Struct, IsAbstract: false };
}

/// <summary>Collects what a file depends on, binding each name once.</summary>
internal static class Dependencies
{
    public static IReadOnlyList<Dependency> Collect(SemanticModel model, Settings settings, CancellationToken cancellationToken)
    {
        var tree = model.SyntaxTree;
        var root = tree.GetCompilationUnitRoot(cancellationToken);
        var index = CompilationIndex.For(model.Compilation);
        var result = new List<Dependency>();
        var seenTypes = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var imported = new HashSet<string>(StringComparer.Ordinal);

        var usings = root.DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
            .OfType<UsingDirectiveSyntax>();
        foreach (var directive in usings)
        {
            if (directive.Name is null)
            {
                continue;
            }

            var plain = directive.Alias is null && directive.StaticKeyword.IsKind(SyntaxKind.None);
            var written = WrittenName(directive.Name);

            // A plain namespace `using` is resolved from the compilation's namespaces, cached per compilation;
            // only aliases, static usings and relative names need the binder.
            var symbol = (plain ? index.Namespace(written) : null) ?? model.GetSymbolInfo(directive.Name, cancellationToken).Symbol;
            if (symbol is INamedTypeSymbol type)
            {
                type = type.OriginalDefinition;
                if (seenTypes.Add(type))
                {
                    result.Add(ForType(directive, type, model.Compilation, settings, null, isUsing: true));
                }

                continue;
            }

            var ns = symbol is INamespaceSymbol namespaceSymbol ? index.FullName(namespaceSymbol) : written;
            if (plain && directive.GlobalKeyword.IsKind(SyntaxKind.None))
            {
                imported.Add(ns);
            }

            var inSource = symbol is INamespaceSymbol declared && index.IsDeclaredInSource(declared);
            var firstParty = inSource || IsFirstPartyNamespace(ns, settings);
            var target = firstParty ? Layers.ClassifyNamespace(ns, null, settings) : null;
            result.Add(new Dependency(directive, ns, ns, null, isUsing: true, firstParty, target, importedVia: null));
        }

        // Names already bound to a type in this file, by text and arity: the same name is bound once.
        var boundNames = new HashSet<(string, int)>();
        var candidates = new NameCollector(index);
        candidates.Visit(root);
        foreach (var name in candidates.Names)
        {
            var key = (name.Identifier.ValueText, name.Arity);
            if (boundNames.Contains(key))
            {
                continue;
            }

            var type = TypeOf(model.GetSymbolInfo(name, cancellationToken));
            if (type is null)
            {
                continue;
            }

            boundNames.Add(key);
            if (!seenTypes.Add(type) || IsDeclaredIn(type, tree))
            {
                continue;
            }

            var ns = NamespaceOf(type);
            result.Add(ForType(name, type, model.Compilation, settings, imported.Contains(ns) ? ns : null, isUsing: false));
        }

        return result;
    }

    /// <summary>Collects the simple names that might refer to a type, outside `using` directives.</summary>
    private sealed class NameCollector(CompilationIndex index) : CSharpSyntaxWalker
    {
        public List<SimpleNameSyntax> Names { get; } = [];

        public override void VisitUsingDirective(UsingDirectiveSyntax node)
        {
        }

        public override void VisitIdentifierName(IdentifierNameSyntax node)
        {
            if (!node.IsVar && index.MightBeType(node))
            {
                Names.Add(node);
            }
        }

        public override void VisitGenericName(GenericNameSyntax node)
        {
            if (index.MightBeType(node))
            {
                Names.Add(node);
            }

            base.VisitGenericName(node);
        }
    }

    /// <summary>The type a name refers to: a type (aliases resolve to their target), the type of a constructor (attributes), or the class declaring an extension method.</summary>
    private static INamedTypeSymbol? TypeOf(SymbolInfo info)
    {
        var symbol = info.Symbol ?? (info.CandidateSymbols.Length > 0 ? info.CandidateSymbols[0] : null);
        var type = symbol switch
        {
            INamedTypeSymbol named => named,
            IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => constructor.ContainingType,
            IMethodSymbol { IsExtensionMethod: true } extension => extension.ContainingType,
            _ => null,
        };
        if (type is null || type.TypeKind == TypeKind.Error)
        {
            return null;
        }

        return type.OriginalDefinition;
    }

    private static Dependency ForType(SyntaxNode node, INamedTypeSymbol type, Compilation compilation, Settings settings, string? importedVia, bool isUsing)
    {
        var ns = NamespaceOf(type);
        var outermost = Outermost(type);
        var reference = outermost.DeclaringSyntaxReferences.FirstOrDefault();
        var inSource = reference is not null && compilation.ContainsSyntaxTree(reference.SyntaxTree);
        var firstParty = inSource || IsFirstPartyNamespace(ns, settings);
        FileInfo? target = null;
        if (inSource)
        {
            target = Layers.ClassifyFile(reference!.SyntaxTree.FilePath, settings);
        }
        else if (firstParty)
        {
            target = Layers.ClassifyNamespace(ns, outermost.Name, settings);
        }

        return new Dependency(node, FullName(type), ns, type, isUsing, firstParty, target, importedVia);
    }

    private static bool IsDeclaredIn(INamedTypeSymbol type, SyntaxTree tree) =>
        Outermost(type).DeclaringSyntaxReferences.Any(reference => reference.SyntaxTree == tree);

    private static bool IsFirstPartyNamespace(string ns, Settings settings)
    {
        foreach (var entry in settings.FirstParty)
        {
            if (ns == entry || ns.StartsWith(entry + ".", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static INamedTypeSymbol Outermost(INamedTypeSymbol type)
    {
        while (type.ContainingType is not null)
        {
            type = type.ContainingType;
        }

        return type;
    }

    public static string NamespaceOf(INamedTypeSymbol type) =>
        type.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : "";

    /// <summary>`System.Collections.Generic.List`, without type parameters; nested types joined with dots.</summary>
    public static string FullName(INamedTypeSymbol type)
    {
        var names = new List<string>();
        for (var current = type; current is not null; current = current.ContainingType)
        {
            names.Add(current.Name);
        }

        names.Reverse();
        var ns = NamespaceOf(type);
        var typeName = string.Join(".", names);
        return ns.Length == 0 ? typeName : ns + "." + typeName;
    }

    private static string WrittenName(NameSyntax name) =>
        name is AliasQualifiedNameSyntax alias ? alias.Name.ToString() : name.ToString().Replace("global::", "");
}
