// Rule benchmark: analyzer time per 1,000 lines on a generated DDD project.
//
//     dotnet run -c Release --project bench/DomainDrivenDesign.Analyzers.Bench -- [--files 400] [--runs 7] [--budget 5] [--out bench-results]
//
// Parsing and compilation set-up are not measured. The number is the analyzer's own execution time as Roslyn
// reports it (settings, classification, binding the names it looks at, and all eight rules), on a fresh
// compilation each run so every cache starts cold. Exits 1 when the median is above the budget.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DomainDrivenDesign.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

const string ProjectDir = "/bench/src/Ordering/";
const int LinesPerFile = 80; // the same file length as the ESLint and Python benchmarks

var files = 400;
var runs = 7;
double? budget = null;
string? output = null;
for (var index = 0; index < args.Length - 1; index += 2)
{
    switch (args[index])
    {
        case "--files": files = int.Parse(args[index + 1], CultureInfo.InvariantCulture); break;
        case "--runs": runs = int.Parse(args[index + 1], CultureInfo.InvariantCulture); break;
        case "--budget": budget = double.Parse(args[index + 1], CultureInfo.InvariantCulture); break;
        case "--out": output = args[index + 1]; break;
        default: throw new ArgumentException($"Unknown option {args[index]}.");
    }
}

(string Folder, string Kind, string Using, string Base)[] layout =
[
    ("Domain/Model", "Entity", "using Ordering.Domain.Errors;", ""),
    ("Domain/Contracts", "Contract", "using Ordering.Domain.Errors;", ""),
    ("Application/Services", "Service", "using Ordering.Application.Interfaces;\nusing Ordering.Domain.Interfaces;", " : IUseCase"),
    ("Infrastructure/Persistence", "Repository", "using Ordering.Domain.Interfaces;\nusing Ordering.Domain.Errors;", " : IPort"),
    ("Presentation/Controllers", "Controller", "using Ordering.Application.Interfaces;", ""),
];

var seed = new (string Path, string Source)[]
{
    ("Domain/Errors/DomainException.cs", "namespace Ordering.Domain.Errors; public class DomainException(string message) : System.Exception(message);"),
    ("Domain/Interfaces/IPort.cs", "namespace Ordering.Domain.Interfaces; public interface IPort { int Next(); }"),
    ("Application/Interfaces/IUseCase.cs", "namespace Ordering.Application.Interfaces; public interface IUseCase { int Next(); }"),
};

var sources = seed.ToList();
for (var index = 0; index < files; index++)
{
    var (folder, kind, usingLines, baseList) = layout[index % layout.Length];
    sources.Add(($"{folder}/X{index}{kind}.cs", Source(index, folder, kind, usingLines, baseList)));
}

var parse = new CSharpParseOptions(LanguageVersion.Latest);
var trees = sources.Select(file => CSharpSyntaxTree.ParseText(file.Source, parse, ProjectDir + file.Path)).ToArray();
var lines = sources.Skip(seed.Length).Sum(file => file.Source.Count(character => character == '\n'));
var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
    .Split(Path.PathSeparator)
    .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
    .Select(path => MetadataReference.CreateFromFile(path))
    .ToArray();

var times = new List<double>();
var problems = 0;
for (var run = 0; run < runs; run++)
{
    var compilation = CSharpCompilation.Create(
        "Ordering",
        trees,
        references,
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    var analyzer = new DddAnalyzer();
    var options = new AnalyzerOptions([], new Options(new Dictionary<string, string> { ["build_property.projectdir"] = ProjectDir }));
    var analysis = new CompilationWithAnalyzersOptions(options, onAnalyzerException: null, concurrentAnalysis: false, logAnalyzerExecutionTime: true);
    var withAnalyzers = compilation.WithAnalyzers([analyzer], analysis);
    problems = (await withAnalyzers.GetAnalyzerDiagnosticsAsync().ConfigureAwait(false)).Length;
    var telemetry = await withAnalyzers.GetAnalyzerTelemetryInfoAsync(analyzer, default).ConfigureAwait(false);
    times.Add(telemetry.ExecutionTime.TotalMilliseconds);
}

times.Sort();
var median = times[times.Count / 2];
var perKloc = median / lines * 1000;
var perFile = median / files;
var report = new StringBuilder()
    .AppendLine("## C# rule benchmark")
    .AppendLine()
    .AppendLine("| Files | Lines | Rule time per file | Rule time per 1,000 lines | Budget |")
    .AppendLine("| ----- | ----- | ------------------ | ------------------------- | ------ |")
    .AppendLine(CultureInfo.InvariantCulture, $"| {files} | {lines} | {perFile:F3} ms | {perKloc:F2} ms | {(budget is null ? "-" : $"{budget:g} ms")} |")
    .ToString();
Console.WriteLine(report);
if (problems > 0)
{
    Console.Error.WriteLine($"The generated project should be clean, but the analyzer reported {problems} problems.");
    return 1;
}

if (output is not null)
{
    Directory.CreateDirectory(output);
    await File.WriteAllTextAsync(Path.Combine(output, "report.md"), report).ConfigureAwait(false);
}

if (budget is not null && perKloc > budget)
{
    Console.Error.WriteLine($"Over budget: {perKloc:F2} ms > {budget:g} ms per 1,000 lines");
    return 1;
}

return 0;

static string Source(int index, string folder, string kind, string usingLines, string baseList)
{
    var source = new StringBuilder()
        .AppendLine(CultureInfo.InvariantCulture, $"// Generated file {index}.")
        .AppendLine("using System;")
        .AppendLine("using System.Collections.Generic;")
        .AppendLine(usingLines)
        .AppendLine()
        .AppendLine(CultureInfo.InvariantCulture, $"namespace Ordering.{folder.Replace('/', '.')};")
        .AppendLine()
        .AppendLine(CultureInfo.InvariantCulture, $"public sealed class X{index}{kind}{baseList}")
        .AppendLine("{");
    if (baseList.Length > 0)
    {
        source.AppendLine("    public int Next() => 1;");
    }

    var block = 0;
    const string Block = """

    public int Doubled{0}(IReadOnlyList<int> amounts)
    {{
        var total = 0;
        foreach (var amount in amounts)
        {{
            if (amount % 2 == 0)
            {{
                total += amount * 2;
            }}
        }}

        return total;
    }}
""";
    static int Lines(StringBuilder text) => text.ToString().Count(character => character == '\n');
    while (Lines(source) + 15 <= LinesPerFile - 1)
    {
        source.AppendFormat(CultureInfo.InvariantCulture, Block, block++);
        source.AppendLine();
    }

    source.AppendLine("}");
    return source.Append('\n', LinesPerFile - Lines(source)).ToString();
}

internal sealed class Options(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptionsProvider
{
    public override AnalyzerConfigOptions GlobalOptions { get; } = new Values(values);

    public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;

    public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;

    private sealed class Values(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptions
    {
        public override IEnumerable<string> Keys => values.Keys;

        public override bool TryGetValue(string key, out string value) =>
            values.TryGetValue(key, out value!);
    }
}
