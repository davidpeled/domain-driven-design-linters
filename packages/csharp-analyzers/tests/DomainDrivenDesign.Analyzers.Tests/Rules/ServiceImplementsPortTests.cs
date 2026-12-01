using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Xunit;

namespace DomainDrivenDesign.Analyzers.Tests.Rules;

public class ServiceImplementsPortTests
{
    private const string Code = "DDD005";

    private static readonly (string Path, string Source)[] Ports =
    [
        ("Domain/Interfaces/IClock.cs", "namespace Ordering.Domain.Interfaces; public interface IClock { string Now(); }"),
        ("Domain/Interfaces/IRepository.cs", "namespace Ordering.Domain.Interfaces; public interface IRepository<T> { T? Find(string id); }"),
        ("Domain/Interfaces/OrderStore.cs", "namespace Ordering.Domain.Interfaces; public abstract class OrderStore { public abstract void Save(); }"),
        ("Application/Interfaces/IOrderService.cs", "namespace Ordering.Application.Interfaces; public interface IOrderService { }"),
        ("Domain/Interfaces/Ports.cs", "namespace Ordering.Domain.Interfaces; public static class Ports { public interface IIdGenerator { string Next(); } }"),
        ("Domain/Contracts/OrderContract.cs", "namespace Ordering.Domain.Contracts; public interface INotAPort { }"),
        ("Infrastructure/Persistence/RepositoryBase.cs", "namespace Ordering.Infrastructure.Persistence; public abstract class RepositoryBase : Ordering.Domain.Interfaces.IClock { public abstract string Now(); }"),
    ];

    private static IReadOnlyList<Diagnostic> Check(string path, string source, IReadOnlyDictionary<string, string>? settings = null) =>
        Analyze.Files([.. Ports, (path, source)], settings).Only(Code);

    [Theory]
    [InlineData("Infrastructure/Runtime/SystemClockAdapter.cs", "using Ordering.Domain.Interfaces;\nclass SystemClockAdapter : IClock { public string Now() => \"\"; }")]
    [InlineData("Infrastructure/Persistence/PostgresOrderRepository.cs", "using Ordering.Domain.Interfaces;\nclass PostgresOrderRepository : IRepository<string> { public string? Find(string id) => null; }")]
    [InlineData("Infrastructure/Persistence/SqlOrderRepository.cs", "class SqlOrderRepository : Ordering.Domain.Interfaces.OrderStore { public override void Save() {} }")]
    [InlineData("Infrastructure/Persistence/CachedOrderRepository.cs", "using Ordering.Infrastructure.Persistence;\nclass CachedOrderRepository : RepositoryBase { public override string Now() => \"\"; }")]
    [InlineData("Application/Services/OrderService.cs", "using Ordering.Application.Interfaces;\nnamespace Ordering.Application.Services;\npublic sealed class OrderService : System.IDisposable, IOrderService { public void Dispose() {} }")]
    [InlineData("Application/Services/OrderService.cs", "using Ordering.Application.Interfaces;\npartial class OrderService : IOrderService { }\npartial class OrderService { }")]
    [InlineData("Application/Services/OrderService.cs", "abstract class OrderServiceBase { }\ninterface ILocal { }\nenum Mode { A }\ndelegate void Handler();")]
    [InlineData("Infrastructure/Runtime/GuidIdGeneratorAdapter.cs", "class GuidIdGeneratorAdapter : Ordering.Domain.Interfaces.Ports.IIdGenerator { public string Next() => \"\"; }")]
    [InlineData("Domain/Model/OrderEntity.cs", "class Order { }")]
    [InlineData("Infrastructure/Config/EnvironmentConfig.cs", "static class EnvironmentConfig { }")]
    public void Valid(string path, string source)
    {
        Assert.Empty(Check(path, source));
    }

    [Fact]
    public void A_class_without_a_port_is_reported()
    {
        var problems = Check("Infrastructure/Runtime/SystemClockAdapter.cs", "namespace Ordering.Infrastructure.Runtime;\n\npublic class SystemClockAdapter { }");
        Assert.Equal(["DDD005 3:14"], problems.Brief());
        Assert.Equal(
            "SystemClockAdapter must implement a port (an interface from an Interfaces/ folder) so callers and the " +
            "composition root depend on the abstraction, not on this class.",
            problems[0].GetMessage());
    }

    [Fact]
    public void An_interface_outside_interfaces_does_not_count()
    {
        var problems = Check(
            "Application/Services/OrderService.cs",
            "using Ordering.Domain.Contracts;\ninterface IOrderServicePort { }\nclass OrderService : INotAPort, IOrderServicePort, System.IDisposable { public void Dispose() {} }");
        Assert.Equal(["DDD005 3:7"], problems.Brief());
        Assert.StartsWith(
            "OrderService implements INotAPort, IOrderServicePort, System.IDisposable, but none of them is a port",
            problems[0].GetMessage(),
            System.StringComparison.Ordinal);
    }

    [Fact]
    public void A_concrete_base_class_does_not_count()
    {
        var problems = Check(
            "Infrastructure/Persistence/PostgresOrderRepository.cs",
            "class Base { }\nclass PostgresOrderRepository : Base { }");
        Assert.Equal(["DDD005 1:7", "DDD005 2:7"], problems.Brief());
    }

    [Fact]
    public void Records_structs_and_static_classes_are_checked()
    {
        var problems = Check(
            "Application/Strategies/PricingStrategy.cs",
            "record PricingStrategy(int Rate);\nstruct CheapStrategy { }\nstatic class OrderStrategy { }");
        Assert.Equal(["DDD005 1:8", "DDD005 2:8", "DDD005 3:14"], problems.Brief());
    }

    [Fact]
    public void Kinds_and_port_locations_can_be_changed()
    {
        var settings = Analyze.Settings(
            ("ddd.rules.service-implements-port.kinds", "Adapter"),
            ("ddd.rules.service-implements-port.port_folders", "Contracts"),
            ("ddd.rules.service-implements-port.port_kinds", ""));
        Assert.Empty(Check("Application/Services/OrderService.cs", "class OrderService { }", settings));
        Assert.Empty(Check("Infrastructure/Runtime/ClockAdapter.cs", "using Ordering.Domain.Contracts;\nclass ClockAdapter : INotAPort { }", settings));
        Assert.Single(Check("Infrastructure/Runtime/ClockAdapter.cs", "using Ordering.Domain.Interfaces;\nclass ClockAdapter : IClock { public string Now() => \"\"; }", settings));
    }

    [Fact]
    public void Ports_from_other_projects_are_classified_by_namespace()
    {
        var domain = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create(
                "Ordering.Domain",
                [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText("namespace Ordering.Domain.Interfaces; public interface IClock { }")],
                Analyze.Framework,
                new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .ToMetadataReference();
        var problems = Analyze.Files(
            [("Runtime/SystemClockAdapter.cs", "class SystemClockAdapter : Ordering.Domain.Interfaces.IClock { }")],
            projectDir: "/repo/src/Ordering.Infrastructure/",
            assemblyName: "Ordering.Infrastructure",
            references: [domain]);
        Assert.Empty(problems);
    }
}
