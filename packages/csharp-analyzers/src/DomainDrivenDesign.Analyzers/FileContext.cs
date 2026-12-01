using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace DomainDrivenDesign.Analyzers;

/// <summary>One file being analyzed. Classification and dependencies are computed once and shared by every rule.</summary>
internal sealed class FileContext(
    SemanticModel model,
    FileInfo info,
    Settings settings,
    Action<Diagnostic> report,
    CancellationToken cancellationToken)
{
    private IReadOnlyList<Dependency>? _dependencies;

    public SemanticModel Model { get; } = model;

    public SyntaxTree Tree => Model.SyntaxTree;

    public CompilationUnitSyntax Root => Tree.GetCompilationUnitRoot(CancellationToken);

    public FileInfo Info { get; } = info;

    public Settings Settings { get; } = settings;

    public CancellationToken CancellationToken { get; } = cancellationToken;

    public IReadOnlyList<Dependency> Dependencies =>
        _dependencies ??= Analyzers.Dependencies.Collect(Model, Settings, CancellationToken);

    /// <summary>Where a type from this compilation or a referenced one sits in the layer layout.</summary>
    public FileInfo? Classify(INamedTypeSymbol type)
    {
        while (type.ContainingType is not null)
        {
            type = type.ContainingType;
        }

        foreach (var reference in type.DeclaringSyntaxReferences)
        {
            if (Model.Compilation.ContainsSyntaxTree(reference.SyntaxTree))
            {
                return Layers.ClassifyFile(reference.SyntaxTree.FilePath, Settings);
            }
        }

        return Layers.ClassifyNamespace(Analyzers.Dependencies.NamespaceOf(type), type.Name, Settings);
    }

    public void Report(Rule rule, SyntaxNode node, string message) => Report(rule, node.GetLocation(), message);

    public void Report(Rule rule, SyntaxToken token, string message) => Report(rule, token.GetLocation(), message);

    /// <summary>Path-only problems go on the first line, as in the other plugins.</summary>
    public void ReportAtTop(Rule rule, string message) => Report(rule, TopOf(Tree), message);

    public static Location TopOf(SyntaxTree tree) => Location.Create(tree, new TextSpan(0, 0));

    private void Report(Rule rule, Location location, string message) =>
        report(Diagnostic.Create(rule.Descriptor, location, message));

    /// <summary>The identifier of a declaration, so long members are underlined on one line.</summary>
    public static SyntaxToken IdentifierOf(MemberDeclarationSyntax member) => member switch
    {
        BaseTypeDeclarationSyntax type => type.Identifier,
        DelegateDeclarationSyntax @delegate => @delegate.Identifier,
        MethodDeclarationSyntax method => method.Identifier,
        PropertyDeclarationSyntax property => property.Identifier,
        EventDeclarationSyntax @event => @event.Identifier,
        ConstructorDeclarationSyntax constructor => constructor.Identifier,
        DestructorDeclarationSyntax destructor => destructor.Identifier,
        IndexerDeclarationSyntax indexer => indexer.ThisKeyword,
        OperatorDeclarationSyntax @operator => @operator.OperatorToken,
        ConversionOperatorDeclarationSyntax conversion => conversion.Type.GetFirstToken(),
        BaseFieldDeclarationSyntax field => field.Declaration.Variables[0].Identifier,
        _ => member.GetFirstToken(),
    };
}
