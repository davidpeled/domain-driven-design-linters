using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Xunit;

namespace DomainDrivenDesign.Analyzers.Tests.Rules;

public class PortsTypesOnlyTests
{
    private const string Code = "DDD007";
    private const string Port = "Domain/Interfaces/IOrderRepository.cs";

    private static IReadOnlyList<Diagnostic> Check(string source, string path = Port, IReadOnlyDictionary<string, string>? settings = null) =>
        Analyze.File(path, source, settings).Only(Code);

    [Theory]
    [InlineData("using System.Threading.Tasks;\nnamespace Ordering.Domain.Interfaces;\npublic interface IOrderRepository\n{\n    Task<string?> FindAsync(string id);\n    int Count { get; }\n    string this[int index] { get; }\n    event System.EventHandler Changed;\n}")]
    [InlineData("namespace Ordering.Domain.Interfaces\n{\n    public interface IOrderRepository { static abstract IOrderRepository Create(); }\n}")]
    [InlineData("public interface IOrderRepository { interface INested { void M(); } }")]
    [InlineData("public delegate void OrderChanged(string id);")]
    [InlineData("public record OrderQuery(string CustomerId, int Limit = 10);")]
    [InlineData("public sealed class OrderPage { public int Size { get; init; } = 20; public string? Cursor { get; set; } public int Total; public event System.EventHandler? Loaded; }")]
    [InlineData("public readonly record struct OrderId(string Value);")]
    [InlineData("public abstract class OrderStore { public abstract void Save(); public abstract int Count { get; } }")]
    public void Valid(string source)
    {
        Assert.Empty(Check(source));
    }

    [Fact]
    public void Files_that_are_not_ports_are_not_checked()
    {
        Assert.Empty(Check("public static class Helpers { public static int Twice(int x) => x * 2; }", "Domain/Contracts/OrderContract.cs"));
    }

    [Fact]
    public void Default_interface_implementations_are_reported()
    {
        var problems = Check(
            "public interface IOrderRepository\n{\n    string Find(string id) => id;\n    int Count { get { return 0; } }\n    static int Limit => 10;\n    const int Max = 5;\n    static int counter;\n}");
        Assert.Equal(["DDD007 3:12", "DDD007 4:9", "DDD007 5:16", "DDD007 6:15", "DDD007 7:16"], problems.Brief());
        Assert.Equal(
            "Ports hold types only. Move this out of the port file: an implementation belongs in an adapter, a value in " +
            "a contract or constants file.",
            problems[0].GetMessage());
    }

    [Fact]
    public void Classes_with_logic_are_reported()
    {
        var problems = Check(
            "public class OrderRepository\n{\n    public OrderRepository() { }\n    public void Save() { }\n    public static OrderRepository operator +(OrderRepository a, OrderRepository b) => a;\n    public string this[int i] => \"\";\n    public event System.EventHandler Changed { add { } remove { } }\n}");
        Assert.Equal(["DDD007 3:12", "DDD007 4:17", "DDD007 5:44", "DDD007 6:19", "DDD007 7:38"], problems.Brief());
    }

    [Fact]
    public void Enums_top_level_statements_and_nested_logic_are_reported()
    {
        var problems = Check(
            "System.Console.WriteLine();\npublic enum Channel { Email }\npublic interface IOrderRepository { class Default { void M() { } } }");
        Assert.Equal(["DDD007 1:1", "DDD007 2:13", "DDD007 3:58"], problems.Brief());
    }

    [Fact]
    public void Any_file_in_interfaces_is_a_port()
    {
        Assert.Single(Check("public static class ClockDefaults { public const string Zone = \"UTC\"; }", "Application/Interfaces/ClockDefaults.cs"));
    }

    [Fact]
    public void Port_locations_can_be_changed()
    {
        var settings = Analyze.Settings(
            ("ddd.rules.ports-types-only.port_folders", "Ports"),
            ("ddd.rules.ports-types-only.port_kinds", ""),
            ("ddd.layers.domain.extra_subfolders", "Ports"));
        Assert.Empty(Check("public enum Channel { Email }", Port, settings));
        Assert.Single(Check("public enum Channel { Email }", "Domain/Ports/Channel.cs", settings));
    }
}
