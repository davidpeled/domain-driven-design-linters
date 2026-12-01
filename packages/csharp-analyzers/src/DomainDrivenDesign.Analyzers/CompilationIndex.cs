using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DomainDrivenDesign.Analyzers;

/// <summary>
/// Per-compilation lookups that keep binding (the costly part of the analysis) to the names that need it:
/// the type names the compilation and its references declare, and namespaces resolved by name.
/// </summary>
internal sealed class CompilationIndex
{
    private static readonly ConditionalWeakTable<Compilation, CompilationIndex> Cache = new();

    private readonly Compilation _compilation;
    private readonly HashSet<string> _typeNames;
    private readonly ConcurrentDictionary<string, INamespaceSymbol?> _namespaces = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<INamespaceSymbol, (string Name, bool InSource)> _namespaceInfo = new(SymbolEqualityComparer.Default);

    private CompilationIndex(Compilation compilation)
    {
        _compilation = compilation;
        _typeNames = new HashSet<string>(compilation.Assembly.TypeNames, StringComparer.Ordinal);
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            _typeNames.UnionWith(assembly.TypeNames);
        }
    }

    public static CompilationIndex For(Compilation compilation) => Cache.GetValue(compilation, key => new CompilationIndex(key));

    /// <summary>
    /// A name can refer to a type only when some type has that name (locals, parameters and most members never
    /// do), when it is an attribute (`[Required]` is `RequiredAttribute`), or when it is an invoked member that may
    /// be an extension method.
    /// </summary>
    public bool MightBeType(SimpleNameSyntax name)
    {
        var text = name.Identifier.ValueText;
        if (_typeNames.Contains(text))
        {
            return true;
        }

        return name.Parent switch
        {
            MemberAccessExpressionSyntax access => access.Name == name && access.Parent is InvocationExpressionSyntax,
            AttributeSyntax => _typeNames.Contains(text + "Attribute"),
            QualifiedNameSyntax { Parent: AttributeSyntax } qualified => qualified.Right == name && _typeNames.Contains(text + "Attribute"),
            _ => false,
        };
    }

    /// <summary>The namespace with this full name, or null when there is none (or it is a type).</summary>
    public INamespaceSymbol? Namespace(string fullName) => _namespaces.GetOrAdd(fullName, Resolve);

    public string FullName(INamespaceSymbol ns) => Info(ns).Name;

    /// <summary>The project declares types in this namespace (a merged namespace's locations are costly to list).</summary>
    public bool IsDeclaredInSource(INamespaceSymbol ns) => Info(ns).InSource;

    private (string Name, bool InSource) Info(INamespaceSymbol ns) =>
        _namespaceInfo.GetOrAdd(ns, symbol => (symbol.ToDisplayString(), symbol.Locations.Any(location => location.IsInSource)));

    private INamespaceSymbol? Resolve(string fullName)
    {
        INamespaceSymbol? current = _compilation.GlobalNamespace;
        foreach (var part in fullName.Split('.'))
        {
            INamespaceSymbol? next = null;
            foreach (var member in current.GetNamespaceMembers())
            {
                if (member.Name == part)
                {
                    next = member;
                    break;
                }
            }

            if (next is null)
            {
                return null;
            }

            current = next;
        }

        return current;
    }
}
