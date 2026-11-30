using System.Collections.Generic;
using DomainDrivenDesign.Analyzers.Rules;
using Xunit;

namespace DomainDrivenDesign.Analyzers.Tests;

public class LayersTests
{
    private static readonly Settings Defaults = Settings.Build(new Dictionary<string, string>(), "/repo/src/Ordering/", "Ordering", RuleRegistry.Rules);

    [Theory]
    [InlineData("OrderService", "Order, Service")]
    [InlineData("HTTPServerBuilder", "HTTP, Server, Builder")]
    [InlineData("IOrderRepository", "I, Order, Repository")]
    [InlineData("Order2Service", "Order2, Service")]
    [InlineData("order_value_object", "order, value, object")]
    [InlineData("X", "X")]
    public void Names_split_into_words(string name, string words)
    {
        Assert.Equal(words, string.Join(", ", Names.SplitWords(name)));
    }

    [Theory]
    [InlineData("OrderService", "Service")]
    [InlineData("InMemoryOrderRepository", "Repository")]
    [InlineData("MoneyValueObject", "ValueObject")]
    [InlineData("DbHealthCheck", "HealthCheck")]
    [InlineData("PlaceOrderUseCase", "UseCase")]
    [InlineData("OrderNotFoundException", "Exception")]
    [InlineData("IOrderRepository", "Interface")]
    [InlineData("OrderRepositoryInterface", "Interface")]
    [InlineData("Constants", "Constants")]
    [InlineData("Service", null)]
    [InlineData("Order", null)]
    [InlineData("IdGenerator", null)]
    [InlineData("I", null)]
    public void Kinds_come_from_the_last_words(string name, string? kind)
    {
        Assert.Equal(kind, Layers.KindOf(name, Defaults));
    }

    [Theory]
    [InlineData("/repo/src/Ordering/Domain/Model/OrderEntity.cs", "domain", "Model", "Entity")]
    [InlineData("/repo/src/Ordering.Domain/Model/OrderEntity.cs", "domain", "Model", "Entity")]
    [InlineData("/repo/src/Acme.Sales.Domain/Model/OrderEntity.cs", "domain", "Model", "Entity")]
    [InlineData("/repo/src/Acme.Sales.Infrastructure/Persistence/SqlOrderRepository.cs", "infrastructure", "Persistence", "Repository")]
    [InlineData("/repo/src/Acme.Sales.Presentation/Controllers/OrderController.cs", "presentation", "Controllers", "Controller")]
    [InlineData("/repo/src/Ordering/Billing/Application/Services/InvoiceService.cs", "application", "Services", "Service")]
    [InlineData("/repo/src/Ordering/Domain/Model/Order.Validation.cs", "domain", "Model", null)]
    [InlineData("/repo/src/Ordering/Application/Services/OrderService.Logging.cs", "application", "Services", "Service")]
    [InlineData(@"C:\repo\src\Ordering\Domain\Model\OrderEntity.cs", null, null, null)]
    [InlineData("/repo/src/Ordering/Domain/Model/OrderEntityTests.cs", null, null, null)]
    [InlineData("/repo/src/Ordering/Domain/Model/OrderEntityTest.cs", null, null, null)]
    [InlineData("/repo/src/Ordering.Domain.Tests/Model/OrderEntity.cs", null, null, null)]
    [InlineData("/repo/src/Ordering/Tests/Domain/OrderEntity.cs", null, null, null)]
    [InlineData("/repo/src/Ordering/Domain/obj/Debug/GlobalUsings.g.cs", null, null, null)]
    [InlineData("/repo/src/Ordering/Domain/Model/README.md", null, null, null)]
    [InlineData("/repo/src/Ordering/Program.cs", null, null, null)]
    public void Files_are_classified_by_path(string path, string? layer, string? folder, string? kind)
    {
        var info = Layers.ClassifyFile(path, Defaults);
        Assert.Equal(layer, info?.Layer.Name);
        if (info is not null)
        {
            Assert.Equal(folder, info.Folders.Count > 0 ? info.Folders[0] : null);
            Assert.Equal(kind, info.Kind);
        }
    }

    [Fact]
    public void Windows_paths_are_classified()
    {
        var settings = Settings.Build(new Dictionary<string, string>(), @"C:\repo\src\Ordering\", "Ordering", RuleRegistry.Rules);
        var info = Layers.ClassifyFile(@"C:\repo\src\Ordering\Domain\Model\OrderEntity.cs", settings);
        Assert.Equal("Domain/Model/OrderEntity.cs", info?.DisplayPath);
    }

    [Theory]
    [InlineData("Ordering.Infrastructure.Persistence", "PostgresOrderRepository", "infrastructure", "Repository")]
    [InlineData("Ordering.Application.Interfaces", "IOrderService", "application", "Interface")]
    [InlineData("Ordering.Shared", "Guard", null, null)]
    [InlineData("Acme.Sales.Infrastructure.Persistence", "SqlOrderRepository", "infrastructure", "Repository")]
    [InlineData("Acme.Sales.Application.Services", "OrderService", "application", "Service")]
    public void Namespaces_are_classified_by_segment(string ns, string type, string? layer, string? kind)
    {
        var info = Layers.ClassifyNamespace(ns, type, Defaults);
        Assert.Equal(layer, info?.Layer.Name);
        Assert.Equal(kind, info?.Kind);
    }
}
