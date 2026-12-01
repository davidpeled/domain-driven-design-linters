using System.Collections.Generic;
using Xunit;

namespace DomainDrivenDesign.Analyzers.Tests.Rules;

public class LayerImportsTests
{
    private const string Code = "DDD003";

    /// <summary>One type per layer folder, so files under test have something to depend on.</summary>
    private static readonly (string Path, string Source)[] Project =
    [
        ("Domain/Model/OrderEntity.cs", "namespace Ordering.Domain.Model; public class Order {}"),
        ("Domain/Interfaces/IClock.cs", "namespace Ordering.Domain.Interfaces; public interface IClock {}"),
        ("Application/Interfaces/IOrderNotifier.cs", "namespace Ordering.Application.Interfaces; public interface IOrderNotifier {}"),
        ("Application/Services/OrderService.cs", "namespace Ordering.Application.Services; public class OrderService {}"),
        ("Infrastructure/Persistence/PostgresOrderRepository.cs", "namespace Ordering.Infrastructure.Persistence; public class PostgresOrderRepository { public static void Reset() {} public sealed class Options {} }"),
        ("Infrastructure/Config/EnvironmentConfig.cs", "namespace Ordering.Infrastructure.Config; public static class EnvironmentConfig { public static int Port() => 1; public static int Twice(this int value) => value * 2; }"),
        ("Presentation/Controllers/OrderController.cs", "namespace Ordering.Presentation.Controllers; public class OrderController {}"),
        ("Shared/Guard.cs", "namespace Ordering.Shared; public static class Guard {}"),
    ];

    private static IReadOnlyList<Microsoft.CodeAnalysis.Diagnostic> Check(string path, string source, IReadOnlyDictionary<string, string>? settings = null) =>
        Analyze.Files([.. Project, (path, source)], settings).Only(Code);

    [Theory]
    [InlineData("Domain/Model/LineEntity.cs", "using Ordering.Domain.Interfaces;\nnamespace Ordering.Domain.Model;\nclass Line { Order? order; IClock? clock; }")]
    [InlineData("Application/Services/BillingService.cs", "using Ordering.Domain.Model;\nusing Ordering.Application.Interfaces;\nclass B { Order? o; IOrderNotifier? n; }")]
    [InlineData("Infrastructure/Notifications/EmailAdapter.cs", "using Ordering.Application.Interfaces;\nusing Ordering.Domain.Model;\nclass E : IOrderNotifier { Order? o; }")]
    [InlineData("Presentation/Controllers/BillingController.cs", "using Ordering.Application.Services;\nusing Ordering.Domain.Model;\nclass C { Order? o; }")]
    [InlineData("Domain/Model/LineEntity.cs", "using Ordering.Shared;\nclass L { void M() => Guard.ToString(); }")]
    [InlineData("Domain/Model/LineEntity.cs", "using System.Collections.Generic;\nclass L { List<int> items = new(); }")]
    [InlineData("Bootstrap/CompositionRoot.cs", "using Ordering.Infrastructure.Persistence;\nclass R { PostgresOrderRepository? r; }")]
    [InlineData("Domain/Model/LineEntity.cs", "class L { void M() { var order = new Ordering.Domain.Model.Order(); } }")]
    public void Valid(string path, string source)
    {
        Assert.Empty(Check(path, source));
    }

    [Fact]
    public void Domain_must_not_use_infrastructure()
    {
        var problems = Check(
            "Domain/Model/LineEntity.cs",
            "using Ordering.Infrastructure.Persistence;\nnamespace Ordering.Domain.Model;\nclass Line { PostgresOrderRepository? repository; }");
        var problem = Assert.Single(problems);
        Assert.Equal("DDD003 1:1", Assert.Single(problems.Brief()));
        Assert.Equal(
            "Domain/ must not depend on Infrastructure/Persistence/ (Ordering.Infrastructure.Persistence). " +
            "Domain/ may depend on: domain. Dependencies point inward; depend on a port instead.",
            problem.GetMessage());
    }

    [Fact]
    public void Fully_qualified_names_are_dependencies()
    {
        var problems = Check(
            "Domain/Model/LineEntity.cs",
            "namespace Ordering.Domain.Model;\nclass Line\n{\n    Ordering.Infrastructure.Persistence.PostgresOrderRepository? a;\n    Ordering.Infrastructure.Persistence.PostgresOrderRepository? b;\n}");
        Assert.Equal(["DDD003 4:41"], problems.Brief());
        Assert.Contains("(Ordering.Infrastructure.Persistence.PostgresOrderRepository)", problems[0].GetMessage(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void Types_reached_through_a_global_using_are_dependencies()
    {
        var problems = Analyze.Files(
            [.. Project,
            ("GlobalUsings.cs", "global using Ordering.Infrastructure.Config;"),
            ("Domain/Model/LineEntity.cs", "class Line { int port = EnvironmentConfig.Port(); }")]).Only(Code);
        Assert.Equal(["DDD003 1:25"], problems.Brief());
    }

    [Fact]
    public void Extension_methods_are_dependencies_on_their_class()
    {
        var problems = Check(
            "Presentation/Controllers/PortController.cs",
            "using static Ordering.Infrastructure.Config.EnvironmentConfig;\nclass P { int M() => 2.Twice(); }");
        Assert.Equal(["DDD003 1:1"], problems.Brief());
    }

    [Fact]
    public void Nested_types_are_classified_by_their_outer_type()
    {
        // The outer type and the nested one are both named, so both are dependencies on Infrastructure/.
        var problems = Check("Domain/Model/LineEntity.cs", "class L { Ordering.Infrastructure.Persistence.PostgresOrderRepository.Options? options; }");
        Assert.Equal(2, problems.Count);
        Assert.All(problems, problem => Assert.Contains("Infrastructure/Persistence/", problem.GetMessage(), System.StringComparison.Ordinal));
    }

    [Fact]
    public void Tuple_aliases_are_not_dependencies()
    {
        Assert.Empty(Check("Domain/Model/LineEntity.cs", "using Pair = (int Left, int Right);\nclass L { Pair pair; }"));
    }

    [Fact]
    public void Infrastructure_may_use_application_ports_only()
    {
        var problems = Check(
            "Infrastructure/Notifications/EmailAdapter.cs",
            "using Ordering.Application.Interfaces;\nusing Ordering.Application.Services;\nclass E { IOrderNotifier? n; OrderService? s; }");
        Assert.Equal(["DDD003 2:1"], problems.Brief());
        Assert.Contains("Infrastructure/ may depend on: infrastructure, domain, application/interfaces", problems[0].GetMessage(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void Presentation_must_not_use_infrastructure()
    {
        var problems = Check(
            "Presentation/Controllers/HealthController.cs",
            "class H { int Port() => Ordering.Infrastructure.Config.EnvironmentConfig.Port(); }");
        Assert.Equal(["DDD003 1:56"], problems.Brief());
    }

    [Fact]
    public void Application_must_not_use_presentation()
    {
        var problems = Check(
            "Application/Services/BillingService.cs",
            "using Ordering.Presentation.Controllers;\nclass B { }");
        Assert.Equal(["DDD003 1:1"], problems.Brief());
    }

    [Fact]
    public void Unresolved_usings_are_classified_by_their_namespace()
    {
        var problems = Check("Domain/Model/LineEntity.cs", "using Ordering.Infrastructure.Messaging.Kafka;\nclass L {}");
        Assert.Equal(["DDD003 1:1"], problems.Brief());
        Assert.Contains("Infrastructure/Messaging/", problems[0].GetMessage(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void Aliases_and_static_usings_are_dependencies()
    {
        var problems = Check(
            "Domain/Model/LineEntity.cs",
            "using Repo = Ordering.Infrastructure.Persistence.PostgresOrderRepository;\nusing static Ordering.Infrastructure.Config.EnvironmentConfig;\nclass L { void M() { Repo.Reset(); Port(); } }");
        Assert.Equal(["DDD003 1:1", "DDD003 2:1"], problems.Brief());
    }

    [Fact]
    public void Types_from_other_projects_are_classified_by_namespace()
    {
        var infrastructure = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create(
                "Ordering.Infrastructure",
                [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText("namespace Ordering.Infrastructure.Persistence; public class PostgresOrderRepository {}")],
                Analyze.Framework,
                new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary))
            .ToMetadataReference();
        var problems = Analyze.Files(
            [("Model/LineEntity.cs", "class Line { Ordering.Infrastructure.Persistence.PostgresOrderRepository? r; }")],
            projectDir: "/repo/src/Ordering.Domain/",
            assemblyName: "Ordering.Domain",
            references: [infrastructure]).Only(Code);
        Assert.Equal(["DDD003 1:50"], problems.Brief());
    }

    [Fact]
    public void One_project_per_layer_with_a_multi_part_name()
    {
        // src/Acme.Sales.Application/Acme.Sales.Application.csproj referencing Acme.Sales.Infrastructure.
        var infrastructure = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create(
                "Acme.Sales.Infrastructure",
                [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText("namespace Acme.Sales.Infrastructure.Persistence; public class SqlOrderRepository {}")],
                Analyze.Framework,
                new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary))
            .ToMetadataReference();
        var problems = Analyze.Files(
            [("Services/OrderService.cs", "using Acme.Sales.Infrastructure.Persistence;\nnamespace Acme.Sales.Application.Services;\nclass OrderService {}")],
            projectDir: "/repo/src/Acme.Sales.Application/",
            assemblyName: "Acme.Sales.Application",
            references: [infrastructure]).Only(Code);
        Assert.Equal(["DDD003 1:1"], problems.Brief());
    }

    [Fact]
    public void Allowed_layers_can_be_changed()
    {
        var settings = Analyze.Settings(("ddd.rules.layer-imports.allow.domain", "domain, infrastructure/config"));
        Assert.Empty(Check("Domain/Model/LineEntity.cs", "using Ordering.Infrastructure.Config;\nclass L { int p = EnvironmentConfig.Port(); }", settings));
        Assert.Single(Check("Domain/Model/LineEntity.cs", "using Ordering.Infrastructure.Persistence;\nclass L {}", settings));
    }

    [Fact]
    public void Layers_without_entries_are_not_checked()
    {
        var settings = Analyze.Settings(("ddd.layers.reporting.kinds", "Report"));
        Assert.Empty(Check("Reporting/SalesReport.cs", "using Ordering.Infrastructure.Persistence;\nclass S {}", settings));
    }
}
