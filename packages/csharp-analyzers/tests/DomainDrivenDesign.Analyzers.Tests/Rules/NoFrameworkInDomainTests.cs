using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Xunit;

namespace DomainDrivenDesign.Analyzers.Tests.Rules;

public class NoFrameworkInDomainTests
{
    private const string Code = "DDD004";
    private const string Path = "Domain/Model/OrderEntity.cs";

    private static IReadOnlyList<Diagnostic> Check(string source, IReadOnlyDictionary<string, string>? settings = null, string path = Path) =>
        Analyze.Files(
            [
                ("Domain/Model/MoneyValueObject.cs", "namespace Ordering.Domain.Model; public record Money(decimal Amount);"),
                ("Shared/Guard.cs", "namespace Ordering.Shared; public static class Guard {}"),
                (path, source),
            ],
            settings).Only(Code);

    [Theory]
    [InlineData("using System;\nclass Order { Guid id; DateTime at; decimal total; }")]
    [InlineData("using System.Collections.Generic;\nusing System.Linq;\nclass Order { List<int> lines = new(); int Count() => lines.Count(); }")]
    [InlineData("using System.Threading;\nusing System.Threading.Tasks;\ninterface IOrders { Task<int> CountAsync(CancellationToken ct); }")]
    [InlineData("using System.Text.RegularExpressions;\nclass Order { Regex sku = new(\"^[A-Z]+$\"); }")]
    [InlineData("using Ordering.Domain.Model;\nusing Ordering.Shared;\nclass Order { Money? total; }")]
    [InlineData("class Order { System.Collections.Immutable.ImmutableArray<int> lines; }")]
    [InlineData("class Order { string name = \"\"; int count; object? tag; }")]
    [InlineData("[System.Obsolete]\nclass Order { }")]
    public void Valid(string source)
    {
        Assert.Empty(Check(source));
    }

    [Fact]
    public void Outside_the_domain_anything_goes()
    {
        Assert.Empty(Check("using System.IO;\nclass Repo { void M() => File.Delete(\"x\"); }", path: "Infrastructure/Persistence/FileOrderRepository.cs"));
    }

    [Fact]
    public void Io_namespaces_are_reported_once_at_the_using()
    {
        var problems = Check("using System.IO;\nclass Order { void M() { File.Delete(\"x\"); Directory.Exists(\"y\"); } }");
        Assert.Equal(["DDD004 1:1"], problems.Brief());
        Assert.Equal(
            "Domain/ is framework-free: namespace \"System.IO\" is not on its allow-list. Define a port in " +
            "Domain/Interfaces/ and implement it in infrastructure, or add it to " +
            "ddd.rules.no-framework-in-domain.allow if it is a pure library.",
            problems[0].GetMessage());
    }

    [Fact]
    public void Types_named_without_a_using_are_reported()
    {
        var problems = Check("class Order\n{\n    System.Net.Http.HttpClient? client;\n    System.Text.Json.JsonSerializerOptions? json;\n}");
        Assert.Equal(["DDD004 3:21", "DDD004 4:22"], problems.Brief());
        Assert.Contains("type \"System.Net.Http.HttpClient\"", problems[0].GetMessage(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void Ambient_runtime_types_in_system_are_denied()
    {
        var problems = Check("using System;\nclass Order { void M() { Console.WriteLine(Environment.MachineName); var r = new Random(); } }");
        Assert.Equal(["DDD004 2:26", "DDD004 2:44", "DDD004 2:82"], problems.Brief());
    }

    [Fact]
    public void Attributes_from_frameworks_are_reported()
    {
        var problems = Check("using System.ComponentModel.DataAnnotations;\nclass Order { [Required] public string Name { get; set; } = \"\"; }");
        Assert.Equal(["DDD004 1:1"], problems.Brief());
        var qualified = Check("class Order { [System.ComponentModel.DataAnnotations.Required] public string Name { get; set; } = \"\"; }");
        Assert.Equal(["DDD004 1:54"], qualified.Brief());
    }

    [Fact]
    public void Unresolved_usings_are_reported_by_name()
    {
        var problems = Check("using Microsoft.EntityFrameworkCore;\nclass Order {}");
        Assert.Equal(["DDD004 1:1"], problems.Brief());
        Assert.Contains("\"Microsoft.EntityFrameworkCore\"", problems[0].GetMessage(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void A_namespace_using_is_allowed_when_a_type_in_it_is()
    {
        var problems = Check("using System.Threading;\nclass Order { CancellationToken ct; Thread? t; }");
        Assert.Equal(["DDD004 2:37"], problems.Brief());
    }

    [Fact]
    public void Packages_can_be_allowed()
    {
        var settings = Analyze.Settings(("ddd.rules.no-framework-in-domain.allow", "System.IO, System.Text.Json.*"));
        Assert.Empty(Check("using System.IO;\nusing System.Text.Json;\nusing System.Text.Json.Serialization;\nclass Order { }", settings));
    }

    [Fact]
    public void Standard_namespaces_can_be_added_or_replaced()
    {
        Assert.Empty(Check("using System.IO;\nclass Order { }", Analyze.Settings(("ddd.rules.no-framework-in-domain.allow_stdlib", "System.IO"))));
        var replaced = Check("using System.Linq;\nclass Order { }", Analyze.Settings(("ddd.rules.no-framework-in-domain.stdlib", "System")));
        Assert.Equal(["DDD004 1:1"], replaced.Brief());
    }

    [Fact]
    public void The_deny_list_can_be_changed()
    {
        var settings = Analyze.Settings(("ddd.rules.no-framework-in-domain.deny", "System.Guid, System.Diagnostics.*"));
        var problems = Check("using System;\nclass Order { Guid id; Random? r; System.Diagnostics.CodeAnalysis.NotNullAttribute? a; }", settings);
        Assert.Equal(["DDD004 2:15", "DDD004 2:67"], problems.Brief());
    }

    [Fact]
    public void A_denied_namespace_using_is_reported()
    {
        var settings = Analyze.Settings(("ddd.rules.no-framework-in-domain.deny", "System.Linq, System.Text.*"));
        Assert.Equal(["DDD004 1:1"], Check("using System.Linq;\nclass Order { }", settings).Brief());
        Assert.Equal(["DDD004 1:1"], Check("using System.Text;\nclass Order { }", settings).Brief());
    }

    [Fact]
    public void More_layers_can_be_kept_framework_free()
    {
        var settings = Analyze.Settings(("ddd.rules.no-framework-in-domain.layers", "domain, application"));
        var problems = Check("using System.Net.Http;\nclass OrderService { }", settings, "Application/Services/OrderService.cs");
        Assert.Equal(["DDD004 1:1"], problems.Brief());
        Assert.StartsWith("Application/ is framework-free", problems[0].GetMessage(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void First_party_namespaces_can_be_configured()
    {
        var settings = Analyze.Settings(("ddd.first_party", "Ordering, Acme"));
        Assert.Empty(Check("using Acme.Primitives;\nclass Order { }", settings));
        Assert.Single(Check("using Acme.Primitives;\nclass Order { }"));
    }

    [Fact]
    public void Types_in_the_global_namespace_are_ignored()
    {
        var problems = Analyze.Files(
            [("Shared/Legacy.cs", "public class Legacy {}"), (Path, "class Order { Legacy? legacy; }")],
            assemblyName: "Other").Only(Code);
        Assert.Empty(problems);
    }
}
