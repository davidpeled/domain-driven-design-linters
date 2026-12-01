using System.Linq;
using DomainDrivenDesign.Analyzers.Rules;
using Xunit;

namespace DomainDrivenDesign.Analyzers.Tests;

public class SettingsTests
{
    private static string ConfigError(params (string Key, string Value)[] pairs)
    {
        var problems = Analyze.File("Domain/Model/OrderEntity.cs", "class Order {}", Analyze.Settings(pairs));
        var problem = Assert.Single(problems);
        Assert.Equal("DDD000", problem.Id);
        Assert.Equal(0, problem.Location.SourceSpan.Start);
        return problem.GetMessage();
    }

    [Theory]
    [InlineData("ddd.colour", "x", "ddd.colour is not a known setting.")]
    [InlineData("ddd.layers.domain.colour", "x", "ddd.layers.domain.colour is not a known setting. A layer takes: enabled, extra_kinds, extra_subfolders, folder, kinds, subfolders.")]
    [InlineData("ddd.layers.domain", "x", "ddd.layers.domain needs a name and a key, as in ddd.layers.<name>.<key>.")]
    [InlineData("ddd.layers.domain.enabled", "maybe", "ddd.layers.domain.enabled must be true or false, not \"maybe\".")]
    [InlineData("ddd.layers.domain.folder", "", "ddd.layers.domain.folder must not be empty.")]
    [InlineData("ddd.rules.no-such-rule.x", "1", "ddd.rules.no-such-rule is not a rule.")]
    [InlineData("ddd.rules.depend-on-ports.colour", "x", "ddd.rules.depend-on-ports.colour is not an option of depend-on-ports. Options: layers, kinds.")]
    [InlineData("ddd.rules.depend-on-ports.layers.x", "x", "ddd.rules.depend-on-ports.layers.x is not an option of depend-on-ports.")]
    [InlineData("ddd.rules.file-in-correct-layer.x", "x", "ddd.rules.file-in-correct-layer.x is not an option of file-in-correct-layer. Options: none.")]
    [InlineData("ddd.rules.layer-imports.allow", "domain", "ddd.rules.layer-imports.allow needs a key, as in ddd.rules.layer-imports.allow.<key>.")]
    public void Bad_settings_are_reported_as_ddd000(string key, string value, string message)
    {
        Assert.StartsWith(message, ConfigError((key, value)), System.StringComparison.Ordinal);
    }

    [Fact]
    public void Keys_are_case_insensitive()
    {
        var settings = Analyze.Settings(("DDD.Layers.Presentation.Folder", "Api"));
        var problems = Analyze.File("Application/OrderController.cs", "class C {}", settings);
        Assert.Contains("belongs in Api/", Assert.Single(problems).GetMessage(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void A_layer_can_be_turned_off()
    {
        var settings = Analyze.Settings(("ddd.layers.presentation.enabled", "false"));
        Assert.Empty(Analyze.File("Presentation/Utils/Helper.cs", "class H {}", settings));
        var problems = Analyze.File("Application/OrderController.cs", "class C {}", settings);
        Assert.Empty(problems);
    }

    [Fact]
    public void A_new_layer_can_be_added()
    {
        var settings = Analyze.Settings(("ddd.layers.reporting.kinds", "Report"), ("ddd.layers.reporting.subfolders", "Reports"));
        Assert.Empty(Analyze.File("Reporting/Reports/SalesReport.cs", "class S {}", settings));
        Assert.Equal(["DDD002 1:1"], Analyze.File("Reporting/Other/SalesReport.cs", "class S {}", settings).Brief());
        Assert.Equal(["DDD001 1:1"], Analyze.File("Domain/Model/SalesReport.cs", "class S {}", settings).Brief());
        Assert.Empty(Analyze.File("Reporting/Anything/Sales.cs", "class S {}", Analyze.Settings(("ddd.layers.reporting.folder", "Reporting"))));
    }

    [Fact]
    public void The_root_defaults_to_the_parent_of_the_project_folder()
    {
        // `/repo/src` is the root: a layer folder above it never matches.
        Assert.Empty(Analyze.Files([("/domain/repo/src/Ordering/Shared/Utils/OrderController.cs", "class C {}")]));
        Assert.Single(Analyze.Files([("/repo/src/Domain/Model/OrderController.cs", "class C {}")]));
    }

    [Fact]
    public void The_root_can_be_set_relative_to_the_project()
    {
        var settings = Analyze.Settings(("ddd.root", "./Core"));
        Assert.Empty(Analyze.File("Domain/Model/OrderController.cs", "class C {}", settings));
        Assert.Single(Analyze.File("Core/Domain/Model/OrderController.cs", "class C {}", settings));
        var absolute = Analyze.Settings(("ddd.root", "/repo/src/Ordering/Core/"));
        Assert.Single(Analyze.File("Core/Domain/Model/OrderController.cs", "class C {}", absolute));
        var parent = Analyze.Settings(("ddd.root", "../.."));
        Assert.Single(Analyze.File("Domain/Model/OrderController.cs", "class C {}", parent));
    }

    [Fact]
    public void Without_a_project_folder_the_whole_path_is_searched()
    {
        Assert.Single(Analyze.Files([("/anywhere/Domain/Model/OrderController.cs", "class C {}")], projectDir: null));
        var rooted = Analyze.Settings(("ddd.root", "/anywhere/"));
        Assert.Single(Analyze.Files([("/anywhere/Domain/Model/OrderController.cs", "class C {}")], rooted, projectDir: null));
        Assert.Empty(Analyze.Files([("/elsewhere/Domain/Model/OrderController.cs", "class C {}")], rooted, projectDir: null));
        Assert.Empty(Analyze.Files([("OrderController.cs", "class C {}")], projectDir: "/"));
    }

    [Fact]
    public void Settings_are_loaded_once_per_options()
    {
        var options = new TestOptions();
        var first = DddAnalyzer.LoadSettings(options, "Ordering");
        Assert.Same(first, DddAnalyzer.LoadSettings(options, "Ordering"));
        Assert.NotSame(first, DddAnalyzer.LoadSettings(options, "Billing"));
        Assert.Equal(["Billing"], DddAnalyzer.LoadSettings(options, "Billing.Api").Settings!.FirstParty);
        Assert.Empty(DddAnalyzer.LoadSettings(options, null).Settings!.FirstParty);
    }

    [Fact]
    public void Rule_options_resolve_against_their_defaults()
    {
        var rule = RuleRegistry.Rules.OfType<NoFrameworkInDomain>().Single();
        var options = RuleOptions.Resolve(rule, new System.Collections.Generic.Dictionary<string, string> { ["allow"] = "NodaTime,  , Acme.*" });
        Assert.Equal(["NodaTime", "Acme.*"], options.List("allow"));
        Assert.Contains("System.Linq", options.List("stdlib"));
        Assert.Equal(["domain"], options.List("layers"));
    }

    private sealed class TestOptions : Microsoft.CodeAnalysis.Diagnostics.AnalyzerConfigOptions
    {
        public override System.Collections.Generic.IEnumerable<string> Keys => [];

        public override bool TryGetValue(string key, out string value)
        {
            value = "";
            return false;
        }
    }
}
