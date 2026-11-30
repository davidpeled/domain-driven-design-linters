using Xunit;

namespace DomainDrivenDesign.Analyzers.Tests.Rules;

public class FileInCorrectLayerTests
{
    private const string Code = "DDD001";

    [Theory]
    [InlineData("Presentation/Controllers/OrderController.cs")]
    [InlineData("Application/Services/OrderService.cs")]
    [InlineData("Infrastructure/Persistence/Postgres/PostgresOrderRepository.cs")]
    [InlineData("Domain/Model/MoneyValueObject.cs")]
    [InlineData("Domain/Errors/OrderNotFoundException.cs")]
    [InlineData("Domain/Interfaces/IOrderRepository.cs")]
    [InlineData("Application/Interfaces/IOrderService.cs")]
    [InlineData("Infrastructure/Health/DbHealthCheck.cs")]
    [InlineData("Application/Strategies/PricingStrategy.cs")]
    [InlineData("Infrastructure/Security/TokenStrategy.cs")]
    [InlineData("Domain/Model/Order.cs")]
    [InlineData("Domain/Constants/Constants.cs")]
    [InlineData("Application/Services/OrderService.Logging.cs")]
    [InlineData("Bootstrap/OrderController.cs")]
    [InlineData("Program.cs")]
    public void Valid(string path)
    {
        Assert.Empty(Analyze.File(path, "namespace Ordering; class X {}").Codes(Code));
    }

    [Theory]
    [InlineData("Application/OrderController.cs", "OrderController.cs is a Controller and belongs in Presentation/, not Application/.")]
    [InlineData("Domain/Model/PostgresOrderRepository.cs", "PostgresOrderRepository.cs is a Repository and belongs in Infrastructure/, not Domain/.")]
    [InlineData("Presentation/Controllers/OrderService.cs", "OrderService.cs is a Service and belongs in Application/, not Presentation/.")]
    [InlineData("Infrastructure/Mapping/OrderEntity.cs", "OrderEntity.cs is an Entity and belongs in Domain/, not Infrastructure/.")]
    [InlineData("Presentation/Views/IOrderView.cs", "IOrderView.cs is an Interface and belongs in Domain/ or Application/, not Presentation/.")]
    [InlineData("Presentation/Views/OrderPricingStrategy.cs", "OrderPricingStrategy.cs is a Strategy and belongs in Application/ or Infrastructure/, not Presentation/.")]
    public void Invalid(string path, string message)
    {
        var problems = Analyze.File(path, "namespace Ordering; class X {}").Only(Code);
        var problem = Assert.Single(problems);
        Assert.StartsWith(message, problem.GetMessage(), System.StringComparison.Ordinal);
        Assert.Equal(0, problem.Location.SourceSpan.Start);
    }

    [Fact]
    public void A_kind_can_be_moved_to_another_layer()
    {
        var settings = Analyze.Settings(
            ("ddd.layers.application.extra_kinds", "Controller"),
            ("ddd.layers.application.extra_subfolders", "Controllers"));
        Assert.Empty(Analyze.File("Application/Controllers/OrderController.cs", "class X {}", settings).Codes(Code));
    }

    [Fact]
    public void Kinds_can_be_replaced()
    {
        var settings = Analyze.Settings(("ddd.layers.presentation.kinds", "Endpoint"));
        var problems = Analyze.File("Application/OrderEndpoint.cs", "class X {}", settings).Only(Code);
        Assert.Contains("belongs in Presentation/", Assert.Single(problems).GetMessage(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void The_interface_prefix_can_be_turned_off()
    {
        var settings = Analyze.Settings(("ddd.interface_prefix", ""));
        var problems = Analyze.File("Domain/Interfaces/IOrderRepository.cs", "interface IOrderRepository {}", settings).Only(Code);
        Assert.Contains("is a Repository", Assert.Single(problems).GetMessage(), System.StringComparison.Ordinal);
    }
}
