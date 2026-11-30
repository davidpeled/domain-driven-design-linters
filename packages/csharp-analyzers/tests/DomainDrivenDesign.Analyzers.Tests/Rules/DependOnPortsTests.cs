using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Xunit;

namespace DomainDrivenDesign.Analyzers.Tests.Rules;

public class DependOnPortsTests
{
    private const string Code = "DDD006";

    private static readonly (string Path, string Source)[] Project =
    [
        ("Application/Interfaces/IOrderService.cs", "namespace Ordering.Application.Interfaces; public interface IOrderService { }"),
        ("Application/Services/OrderService.cs", "namespace Ordering.Application.Services; public class OrderService : Ordering.Application.Interfaces.IOrderService { public static OrderService Create() => new(); }"),
        ("Application/Services/OrderServiceBase.cs", "namespace Ordering.Application.Services; public abstract class OrderServiceBase { }"),
        ("Application/Services/IPricingService.cs", "namespace Ordering.Application.Services; public interface IPricingService { }"),
        ("Application/Policies/OrderSizePolicy.cs", "namespace Ordering.Application.Policies; public static class OrderSizePolicy { public static void Check() {} }"),
        ("Domain/Interfaces/IClock.cs", "namespace Ordering.Domain.Interfaces; public interface IClock { }"),
        ("Infrastructure/Runtime/SystemClockAdapter.cs", "namespace Ordering.Infrastructure.Runtime; public class SystemClockAdapter : Ordering.Domain.Interfaces.IClock { }"),
    ];

    private static IReadOnlyList<Diagnostic> Check(string path, string source, IReadOnlyDictionary<string, string>? settings = null) =>
        Analyze.Files([.. Project, (path, source)], settings).Only(Code);

    [Theory]
    [InlineData("Presentation/Controllers/OrderController.cs", "using Ordering.Application.Interfaces;\nclass OrderController { IOrderService? orders; }")]
    [InlineData("Presentation/Controllers/OrderController.cs", "using Ordering.Application.Services;\nclass OrderController { IPricingService? pricing; OrderServiceBase? b; }")]
    [InlineData("Application/Services/BillingService.cs", "using Ordering.Application.Policies;\nclass BillingService { void M() => OrderSizePolicy.Check(); }")]
    [InlineData("Bootstrap/CompositionRoot.cs", "using Ordering.Application.Services;\nclass Root { OrderService s = new(); }")]
    [InlineData("Infrastructure/Runtime/CachingClockAdapter.cs", "using Ordering.Infrastructure.Runtime;\nclass CachingClockAdapter { SystemClockAdapter inner = new(); }")]
    public void Valid(string path, string source)
    {
        Assert.Empty(Check(path, source));
    }

    [Fact]
    public void A_controller_must_not_depend_on_a_concrete_service()
    {
        var problems = Check(
            "Presentation/Controllers/OrderController.cs",
            "using Ordering.Application.Services;\n\nclass OrderController\n{\n    public OrderController(OrderService orders) { }\n}");
        Assert.Equal(["DDD006 5:28"], problems.Brief());
        Assert.Equal(
            "Depend on the port, not the concrete Service OrderService (Ordering.Application.Services.OrderService). " +
            "Use its interface from an Interfaces/ folder and let the composition root inject the implementation.",
            problems[0].GetMessage());
    }

    [Fact]
    public void Each_type_is_reported_once()
    {
        var problems = Check(
            "Application/Services/BillingService.cs",
            "class BillingService { Ordering.Application.Services.OrderService? a; Ordering.Application.Services.OrderService? b; void M() => Ordering.Application.Services.OrderService.Create(); }");
        Assert.Single(problems);
    }

    [Fact]
    public void Static_usings_of_an_implementation_are_reported()
    {
        var problems = Check("Application/Services/BillingService.cs", "using static Ordering.Application.Services.OrderService;\nclass BillingService { }");
        Assert.Equal(["DDD006 1:1"], problems.Brief());
    }

    [Fact]
    public void Infrastructure_types_are_reported_too()
    {
        var problems = Check("Application/Services/BillingService.cs", "class BillingService { Ordering.Infrastructure.Runtime.SystemClockAdapter? clock; }");
        Assert.Single(problems);
        Assert.Contains("concrete Adapter SystemClockAdapter", problems[0].GetMessage(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void Layers_and_kinds_can_be_changed()
    {
        var settings = Analyze.Settings(
            ("ddd.rules.depend-on-ports.layers", "infrastructure"),
            ("ddd.rules.depend-on-ports.kinds", "Adapter"));
        Assert.Empty(Check("Presentation/Controllers/OrderController.cs", "class C { Ordering.Application.Services.OrderService? s; }", settings));
        Assert.Single(Check("Infrastructure/Runtime/CachingClockAdapter.cs", "class CachingClockAdapter { Ordering.Infrastructure.Runtime.SystemClockAdapter? inner; }", settings));
    }
}
