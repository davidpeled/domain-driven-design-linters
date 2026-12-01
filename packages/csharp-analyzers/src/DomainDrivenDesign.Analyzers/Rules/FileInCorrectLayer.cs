using System.Collections.Generic;
using System.Linq;

namespace DomainDrivenDesign.Analyzers.Rules;

/// <summary>DDD001 file-in-correct-layer: each file kind lives in the layer that owns it.</summary>
internal sealed class FileInCorrectLayer() : Rule(
    "DDD001",
    "file-in-correct-layer",
    "File kind in the wrong layer",
    "Require each file kind (the Kind in NameKind.cs) to live in the layer that owns it.")
{
    public override void Check(FileContext context, RuleOptions options)
    {
        var info = context.Info;
        if (info.NormalizedKind is null ||
            !context.Settings.KindOwners.TryGetValue(info.NormalizedKind, out IReadOnlyList<Layer>? owners) ||
            owners.Contains(info.Layer))
        {
            return;
        }

        var expected = string.Join(" or ", owners.Select(layer => layer.Folder + "/"));
        context.ReportAtTop(
            this,
            $"{info.Name} is {Names.Article(info.Kind!)} {info.Kind} and belongs in {expected}, not {info.Layer.Folder}/. " +
            "Move it, or change ddd.layers.* if this kind belongs here.");
    }
}
