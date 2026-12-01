using System;
using System.Collections.Generic;
using System.Linq;

namespace DomainDrivenDesign.Analyzers;

/// <summary>Where a file (or a type from another project) sits in the layer layout.</summary>
internal sealed class FileInfo(Layer layer, IReadOnlyList<string> folders, string name, string? kind)
{
    public Layer Layer { get; } = layer;

    /// <summary>Folders (or namespace segments) between the layer and the file.</summary>
    public IReadOnlyList<string> Folders { get; } = folders;

    /// <summary>The file name (`OrderService.cs`), or the type name for a type from another project.</summary>
    public string Name { get; } = name;

    /// <summary>The kind as written in the settings (`HealthCheck` for `DbHealthCheck.cs`), if any.</summary>
    public string? Kind { get; } = kind;

    public string? NormalizedKind { get; } = kind is null ? null : Names.Normalize(kind);

    /// <summary>`Domain/Model/OrderEntity.cs`: the layer folder, the folders and the name.</summary>
    public string DisplayPath => string.Join("/", new[] { Layer.Folder }.Concat(Folders).Concat([Name]));
}

/// <summary>File and namespace classification. Rules never parse paths or namespaces themselves.</summary>
internal static class Layers
{
    private const string Constants = "constants";
    private const string InterfaceKind = "interface";
    private static readonly HashSet<string> TestFolders = new(StringComparer.Ordinal) { "test", "tests", "unittests", "integrationtests", "functionaltests", "specs" };
    private static readonly HashSet<string> BuildFolders = new(StringComparer.Ordinal) { "bin", "obj" };

    /// <summary>The kind of a file or type name: the `I` prefix, or the longest known kind made of its last words.</summary>
    public static string? KindOf(string name, Settings settings)
    {
        if (IsInterfaceName(name, settings.InterfacePrefix) && settings.KindNames.TryGetValue(InterfaceKind, out var interfaceKind))
        {
            return interfaceKind;
        }

        if (Names.Normalize(name) == Constants && settings.KindNames.TryGetValue(Constants, out var constants))
        {
            return constants;
        }

        var words = Names.SplitWords(name);
        for (var start = 1; start < words.Count; start++)
        {
            var suffix = Names.Normalize(string.Concat(words.Skip(start)));
            if (settings.KindNames.TryGetValue(suffix, out var kind))
            {
                return kind;
            }
        }

        return null;
    }

    private static bool IsInterfaceName(string name, string prefix) =>
        prefix.Length > 0 &&
        name.Length > prefix.Length &&
        name.StartsWith(prefix, StringComparison.Ordinal) &&
        char.IsUpper(name[prefix.Length]);

    /// <summary>Locates a source file in the layer layout, or null for files outside every layer and for tests.</summary>
    public static FileInfo? ClassifyFile(string path, Settings settings) =>
        settings.FileCache.GetOrAdd(path, key => ClassifyPath(key, settings));

    /// <summary>Locates a namespace (and a type in it) in the layer layout, for types the project does not declare.</summary>
    public static FileInfo? ClassifyNamespace(string ns, string? typeName, Settings settings) =>
        settings.NamespaceCache.GetOrAdd((ns, typeName), key => ClassifySegments(key.Namespace.Split('.'), key.Type, key.Type, settings));

    /// <summary>A port file: in one of the port folders, or of a port kind.</summary>
    public static bool IsPortFile(FileInfo info, IEnumerable<string> portFolders, IEnumerable<string> portKinds)
    {
        var folders = new HashSet<string>(portFolders.Select(Names.Normalize), StringComparer.Ordinal);
        if (info.Folders.Any(folder => folders.Contains(Names.Normalize(folder))))
        {
            return true;
        }

        return info.NormalizedKind is not null && portKinds.Any(kind => Names.Normalize(kind) == info.NormalizedKind);
    }

    private static FileInfo? ClassifyPath(string path, Settings settings)
    {
        var normalized = path.Replace('\\', '/');
        var slash = normalized.LastIndexOf('/');
        var fileName = normalized.Substring(slash + 1);
        if (!fileName.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var stem = fileName.Substring(0, fileName.Length - 3);
        var dot = stem.IndexOf('.');
        var typeName = dot < 0 ? stem : stem.Substring(0, dot);
        if (typeName.EndsWith("Tests", StringComparison.Ordinal) || typeName.EndsWith("Test", StringComparison.Ordinal))
        {
            return null;
        }

        var directory = slash < 0 ? "" : normalized.Substring(0, slash);
        if (settings.Root is not null)
        {
            if (!directory.StartsWith(settings.Root + "/", StringComparison.Ordinal))
            {
                return null;
            }

            directory = directory.Substring(settings.Root.Length + 1);
        }

        var folders = directory.Split(['/'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var folder in folders)
        {
            var normalizedFolder = Names.Normalize(LastDotPart(folder));
            if (TestFolders.Contains(normalizedFolder) || BuildFolders.Contains(Names.Normalize(folder)))
            {
                return null;
            }
        }

        return ClassifySegments(folders, fileName, typeName, settings);
    }

    /// <summary>The innermost folder (or namespace segment) that names a layer wins, so nested bounded contexts get their own layers.</summary>
    private static FileInfo? ClassifySegments(string[] segments, string? name, string? typeName, Settings settings)
    {
        for (var index = segments.Length - 1; index >= 0; index--)
        {
            var layer = settings.LayerByFolder(segments[index]) ?? settings.LayerByFolder(LastDotPart(segments[index]));
            if (layer is null)
            {
                continue;
            }

            var kind = typeName is null ? null : KindOf(typeName, settings);
            return new FileInfo(layer, segments.Skip(index + 1).ToArray(), name ?? "", kind);
        }

        return null;
    }

    private static string LastDotPart(string folder)
    {
        var dot = folder.LastIndexOf('.');
        return dot < 0 ? folder : folder.Substring(dot + 1);
    }
}
