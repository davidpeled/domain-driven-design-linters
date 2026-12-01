using Xunit;

namespace DomainDrivenDesign.Analyzers.Tests.Rules;

public class AllowedLayerSubfoldersTests
{
    private const string Code = "DDD002";

    [Theory]
    [InlineData("Domain/Model/Order.cs")]
    [InlineData("Domain/Interfaces/IClock.cs")]
    [InlineData("Domain/Order.cs")]
    [InlineData("domain/model/Order.cs")]
    [InlineData("Application/UseCases/PlaceOrderUseCase.cs")]
    [InlineData("Application/use-cases/PlaceOrderUseCase.cs")]
    [InlineData("Infrastructure/Anything/Goes/Here/PostgresOrderRepository.cs")]
    [InlineData("Presentation/Endpoints/OrderRouter.cs")]
    [InlineData("Presentation/HttpServerBuilder.cs")]
    [InlineData("Shared/Utils/Slug.cs")]
    public void Valid(string path)
    {
        Assert.Empty(Analyze.File(path, "class X {}").Codes(Code));
    }

    [Theory]
    [InlineData("Domain/Utils/Slug.cs", "Domain/Utils/ is not an allowed folder in Domain/. Allowed: Contracts, Interfaces, Errors, Model, Events, Constants.")]
    [InlineData("Application/Helpers/Retry.cs", "Application/Helpers/ is not an allowed folder in Application/.")]
    [InlineData("Presentation/Services/OrderView.cs", "Presentation/Services/ is not an allowed folder in Presentation/.")]
    public void Invalid(string path, string message)
    {
        var problem = Assert.Single(Analyze.File(path, "class X {}").Only(Code));
        Assert.StartsWith(message, problem.GetMessage(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void Sub_folders_can_be_extended()
    {
        var settings = Analyze.Settings(("ddd.layers.domain.extra_subfolders", "Utils"));
        Assert.Empty(Analyze.File("Domain/Utils/Slug.cs", "class X {}", settings).Codes(Code));
    }

    [Fact]
    public void Sub_folders_can_be_restricted()
    {
        var settings = Analyze.Settings(("ddd.layers.infrastructure.subfolders", "Persistence, Messaging"));
        Assert.Empty(Analyze.File("Infrastructure/Persistence/PostgresOrderRepository.cs", "class X {}", settings).Codes(Code));
        var problem = Assert.Single(Analyze.File("Infrastructure/Http/OrderClient.cs", "class X {}", settings).Only(Code));
        Assert.EndsWith("Allowed: Persistence, Messaging.", problem.GetMessage(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void Any_sub_folder_can_be_allowed()
    {
        var settings = Analyze.Settings(("ddd.layers.domain.subfolders", "any"), ("ddd.layers.domain.extra_subfolders", "Ignored"));
        Assert.Empty(Analyze.File("Domain/Utils/Slug.cs", "class X {}", settings).Codes(Code));
    }

    [Fact]
    public void An_empty_list_allows_no_sub_folder()
    {
        var settings = Analyze.Settings(("ddd.layers.domain.subfolders", ""));
        var problem = Assert.Single(Analyze.File("Domain/Model/Order.cs", "class X {}", settings).Only(Code));
        Assert.EndsWith("Allowed: none.", problem.GetMessage(), System.StringComparison.Ordinal);
    }
}
