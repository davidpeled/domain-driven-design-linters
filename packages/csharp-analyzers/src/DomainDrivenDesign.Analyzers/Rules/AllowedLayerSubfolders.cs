namespace DomainDrivenDesign.Analyzers.Rules;

/// <summary>DDD002 allowed-layer-subfolders: only the configured sub-folders directly inside a layer.</summary>
internal sealed class AllowedLayerSubfolders() : Rule(
    "DDD002",
    "allowed-layer-subfolders",
    "Folder not allowed in this layer",
    "Allow only the configured sub-folders directly inside each layer.")
{
    public override void Check(FileContext context, RuleOptions options)
    {
        var info = context.Info;
        var allowed = info.Layer.Subfolders;
        if (info.Folders.Count == 0 || allowed is null || allowed.ContainsKey(Names.Normalize(info.Folders[0])))
        {
            return;
        }

        var layer = info.Layer.Folder;
        var list = allowed.Count == 0 ? "none" : string.Join(", ", allowed.Values);
        context.ReportAtTop(this, $"{layer}/{info.Folders[0]}/ is not an allowed folder in {layer}/. Allowed: {list}.");
    }
}
