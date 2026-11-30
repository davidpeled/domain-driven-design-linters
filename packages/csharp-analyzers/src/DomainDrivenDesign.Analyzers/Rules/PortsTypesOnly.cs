using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DomainDrivenDesign.Analyzers.Rules;

/// <summary>DDD007 ports-types-only: port files (Interfaces/ and I-prefixed files) hold types only.</summary>
internal sealed class PortsTypesOnly() : Rule(
    "DDD007",
    "ports-types-only",
    "Runtime code in a port",
    "Require port files (Interfaces/ folders and interface files) to hold types only.")
{
    private const string Message =
        "Ports hold types only. Move this out of the port file: an implementation belongs in an adapter, a value " +
        "in a contract or constants file.";

    public override IReadOnlyDictionary<string, OptionSpec> Options { get; } =
        new Dictionary<string, OptionSpec>(StringComparer.Ordinal)
        {
            ["port_folders"] = new(OptionType.List, "Interfaces"),
            ["port_kinds"] = new(OptionType.List, "Interface"),
        };

    public override void Check(FileContext context, RuleOptions options)
    {
        if (!Layers.IsPortFile(context.Info, options.List("port_folders"), options.List("port_kinds")))
        {
            return;
        }

        foreach (var member in context.Root.Members)
        {
            CheckMember(context, member);
        }
    }

    private void CheckMember(FileContext context, MemberDeclarationSyntax member)
    {
        switch (member)
        {
            case BaseNamespaceDeclarationSyntax ns:
                foreach (var child in ns.Members)
                {
                    CheckMember(context, child);
                }

                break;
            case DelegateDeclarationSyntax:
                break;
            case TypeDeclarationSyntax type:
                foreach (var child in type.Members)
                {
                    if (child is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)
                    {
                        CheckMember(context, child);
                    }
                    else if (HasRuntimeCode(child))
                    {
                        context.Report(this, FileContext.IdentifierOf(child), Message);
                    }
                }

                break;
            case GlobalStatementSyntax statement:
                context.Report(this, statement, Message);
                break;
            default:
                // Enums are sets of values: they belong in Contracts/, as TS reports `enum` in a port.
                context.Report(this, FileContext.IdentifierOf(member), Message);
                break;
        }
    }

    /// <summary>A member with a body, an expression body, or a value that is not a default (constants, static fields).</summary>
    private static bool HasRuntimeCode(MemberDeclarationSyntax member) => member switch
    {
        BaseMethodDeclarationSyntax method => method.Body is not null || method.ExpressionBody is not null,
        PropertyDeclarationSyntax property => property.ExpressionBody is not null || HasAccessorBodies(property.AccessorList),
        IndexerDeclarationSyntax indexer => indexer.ExpressionBody is not null || HasAccessorBodies(indexer.AccessorList),
        EventDeclarationSyntax @event => HasAccessorBodies(@event.AccessorList),
        EventFieldDeclarationSyntax => false,
        FieldDeclarationSyntax field => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword) || modifier.IsKind(SyntaxKind.StaticKeyword)),
        _ => true,
    };

    private static bool HasAccessorBodies(AccessorListSyntax? accessors) =>
        accessors is not null && accessors.Accessors.Any(accessor => accessor.Body is not null || accessor.ExpressionBody is not null);
}
