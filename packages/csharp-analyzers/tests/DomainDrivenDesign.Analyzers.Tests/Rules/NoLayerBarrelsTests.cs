using Xunit;

namespace DomainDrivenDesign.Analyzers.Tests.Rules;

public class NoLayerBarrelsTests
{
    private const string Code = "DDD008";

    [Theory]
    [InlineData("GlobalUsings.cs", "global using Ordering.Domain.Model;")]
    [InlineData("Domain/Model/Order.cs", "using System;\nnamespace Ordering.Domain.Model;\nclass Order {}")]
    [InlineData("Domain/Model/Order.cs", "using Money = Ordering.Domain.Model.MoneyValueObject;\nclass Order {}")]
    [InlineData("obj/Debug/net8.0/Ordering.GlobalUsings.g.cs", "global using System.IO;")]
    public void Valid(string path, string source)
    {
        Assert.Empty(Analyze.File(path, source).Codes(Code));
    }

    [Fact]
    public void Global_usings_in_a_layer_are_reported()
    {
        var problems = Analyze.File(
            "Domain/GlobalUsings.cs",
            "global using Ordering.Domain.Model;\nglobal using static System.Math;\nusing System;\n").Only(Code);
        Assert.Equal(["DDD008 1:1", "DDD008 2:1"], problems.Brief());
        Assert.Contains("Remove \"global using Ordering.Domain.Model;\" from Domain/GlobalUsings.cs", problems[0].GetMessage(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void Global_aliases_in_a_layer_are_reported()
    {
        var problems = Analyze.File("Application/Services/Usings.cs", "global using Clock = System.TimeProvider;").Only(Code);
        Assert.Single(problems);
    }
}
