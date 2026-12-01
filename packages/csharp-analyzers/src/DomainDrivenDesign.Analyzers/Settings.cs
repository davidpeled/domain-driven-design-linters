using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DomainDrivenDesign.Analyzers;

/// <summary>A `ddd.*` setting holds a value the analyzer cannot use.</summary>
internal sealed class ConfigException(string message) : Exception(message);

/// <summary>One layer of the layout, with its defaults already overridden by the settings.</summary>
internal sealed class Layer(string name, string folder, IReadOnlyDictionary<string, string> kinds, IReadOnlyDictionary<string, string>? subfolders)
{
    public string Name { get; } = name;

    /// <summary>The folder as written (`Domain`, or `Api` when renamed).</summary>
    public string Folder { get; } = folder;

    public string NormalizedFolder { get; } = Names.Normalize(folder);

    /// <summary>Normalized kind to the kind as written.</summary>
    public IReadOnlyDictionary<string, string> Kinds { get; } = kinds;

    /// <summary>Normalized sub-folder to the name as written, or null when any sub-folder is allowed.</summary>
    public IReadOnlyDictionary<string, string>? Subfolders { get; } = subfolders;
}

/// <summary>Project settings: the default layer layout overridden by `ddd.*` analyzer config keys.</summary>
internal sealed class Settings
{
    public const string Prefix = "ddd.";
    public const string ProjectDirKey = "build_property.projectdir";
    public const string Any = "any";

    /// <summary>Layer name to (file kinds, allowed sub-folders or null for any).</summary>
    public static readonly IReadOnlyList<(string Name, string[] Kinds, string[]? Subfolders)> DefaultLayers =
    [
        ("domain",
            ["Contract", "Interface", "Error", "Exception", "Entity", "ValueObject", "Aggregate", "Event", "Constants"],
            ["Contracts", "Interfaces", "Errors", "Model", "Events", "Constants"]),
        ("application",
            ["Service", "UseCase", "Policy", "Strategy", "Mapper", "Job", "Interface", "Constants"],
            ["Services", "Interfaces", "Policies", "Strategies", "Mappers", "Jobs", "UseCases"]),
        ("infrastructure",
            ["Repository", "Adapter", "Gateway", "Factory", "Resolver", "Migrator", "HealthCheck", "Config", "Strategy", "Mapper", "Client", "Constants"],
            null),
        ("presentation",
            ["Controller", "Router", "Middleware", "Schema", "Builder", "Mapper", "View", "Constants"],
            ["Controllers", "Endpoints", "Middlewares", "Schemas", "Mappers", "Views"]),
    ];

    private static readonly HashSet<string> TopLevelKeys = ["root", "first_party", "interface_prefix"];
    private static readonly HashSet<string> LayerKeys = ["folder", "kinds", "extra_kinds", "subfolders", "extra_subfolders", "enabled"];

    private Settings(
        string? root,
        IReadOnlyList<string> firstParty,
        string interfacePrefix,
        IReadOnlyList<Layer> layers,
        IReadOnlyDictionary<string, RuleOptions> rules)
    {
        Root = root;
        FirstParty = firstParty;
        InterfacePrefix = interfacePrefix;
        Layers = layers;
        Rules = rules;
        var owners = new Dictionary<string, List<Layer>>();
        foreach (var layer in layers)
        {
            foreach (var kind in layer.Kinds)
            {
                if (!owners.TryGetValue(kind.Key, out var list))
                {
                    owners[kind.Key] = list = [];
                    KindNames[kind.Key] = kind.Value;
                }

                list.Add(layer);
            }
        }

        KindOwners = owners.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<Layer>)pair.Value);
    }

    /// <summary>Absolute folder (with `/` separators, no trailing slash) layer folders are searched under; null searches the whole path.</summary>
    public string? Root { get; }

    /// <summary>First namespace segments that count as first-party.</summary>
    public IReadOnlyList<string> FirstParty { get; }

    public string InterfacePrefix { get; }

    public IReadOnlyList<Layer> Layers { get; }

    /// <summary>Normalized kind to the layers it belongs to.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<Layer>> KindOwners { get; }

    /// <summary>Normalized kind to the kind as first written.</summary>
    public Dictionary<string, string> KindNames { get; } = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, RuleOptions> Rules { get; }

    /// <summary>Path to classification, so the rules share one classification per file.</summary>
    public ConcurrentDictionary<string, FileInfo?> FileCache { get; } = new(StringComparer.Ordinal);

    /// <summary>Namespace and type name to classification.</summary>
    public ConcurrentDictionary<(string Namespace, string? Type), FileInfo?> NamespaceCache { get; } = new();

    public Layer? LayerByFolder(string folder)
    {
        var normalized = Names.Normalize(folder);
        foreach (var layer in Layers)
        {
            if (layer.NormalizedFolder == normalized)
            {
                return layer;
            }
        }

        return null;
    }

    public RuleOptions OptionsFor(Rule rule) => Rules[rule.Name];

    /// <summary>Resolves the `ddd.*` keys (possibly none) against the defaults.</summary>
    /// <exception cref="ConfigException">A key is unknown or a value cannot be used.</exception>
    public static Settings Load(AnalyzerConfigOptions options, string? assemblyName, IReadOnlyList<Rule> rules)
    {
        var raw = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var key in options.Keys)
        {
            var lower = key.ToLowerInvariant();
            if (lower.StartsWith(Prefix, StringComparison.Ordinal) && options.TryGetValue(key, out var value))
            {
                raw[lower.Substring(Prefix.Length)] = value.Trim();
            }
        }

        options.TryGetValue(ProjectDirKey, out var projectDir);
        return Build(raw, projectDir, assemblyName, rules);
    }

    /// <summary>Resolves settings from keys without the `ddd.` prefix.</summary>
    public static Settings Build(IReadOnlyDictionary<string, string> raw, string? projectDir, string? assemblyName, IReadOnlyList<Rule> rules)
    {
        var layerOverrides = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        var ruleOverrides = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        foreach (var pair in raw.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            var key = pair.Key;
            if (TopLevelKeys.Contains(key))
            {
                continue;
            }

            if (TrySplit(key, "layers.", out var layerName, out var layerKey))
            {
                if (!LayerKeys.Contains(layerKey))
                {
                    throw new ConfigException($"ddd.{key} is not a known setting. A layer takes: {string.Join(", ", LayerKeys.OrderBy(k => k, StringComparer.Ordinal))}.");
                }

                Group(layerOverrides, layerName)[layerKey] = pair.Value;
                continue;
            }

            if (TrySplit(key, "rules.", out var ruleName, out var option))
            {
                Group(ruleOverrides, ruleName)[option] = pair.Value;
                continue;
            }

            throw new ConfigException($"ddd.{key} is not a known setting. Known: ddd.root, ddd.first_party, ddd.interface_prefix, ddd.layers.<layer>.<key>, ddd.rules.<rule>.<option>.");
        }

        var layers = new List<Layer>();
        var names = DefaultLayers.Select(layer => layer.Name).Concat(layerOverrides.Keys).Distinct(StringComparer.Ordinal);
        foreach (var name in names)
        {
            var given = layerOverrides.TryGetValue(name, out var found) ? found : new Dictionary<string, string>(StringComparer.Ordinal);
            if (given.TryGetValue("enabled", out var enabled) && !ParseBool(enabled, $"ddd.layers.{name}.enabled"))
            {
                continue;
            }

            layers.Add(ResolveLayer(name, given));
        }

        var ruleOptions = new Dictionary<string, RuleOptions>(StringComparer.Ordinal);
        foreach (var rule in rules)
        {
            var given = ruleOverrides.TryGetValue(rule.Name, out var found) ? found : new Dictionary<string, string>(StringComparer.Ordinal);
            ruleOptions[rule.Name] = RuleOptions.Resolve(rule, given);
            ruleOverrides.Remove(rule.Name);
        }

        if (ruleOverrides.Count > 0)
        {
            var unknown = ruleOverrides.Keys.First();
            throw new ConfigException($"ddd.rules.{unknown} is not a rule. Rules: {string.Join(", ", rules.Select(rule => rule.Name))}.");
        }

        var root = ResolveRoot(raw.TryGetValue("root", out var rootSetting) ? rootSetting : null, projectDir);
        var firstParty = raw.TryGetValue("first_party", out var firstPartySetting)
            ? ParseList(firstPartySetting)
            : DefaultFirstParty(assemblyName);
        var prefix = raw.TryGetValue("interface_prefix", out var prefixSetting) ? prefixSetting : "I";
        return new Settings(root, firstParty, prefix, layers, ruleOptions);
    }

    public static IReadOnlyList<string> ParseList(string value) =>
        value.Split(',').Select(item => item.Trim()).Where(item => item.Length > 0).ToArray();

    public static bool ParseBool(string value, string key) => value.ToLowerInvariant() switch
    {
        "true" => true,
        "false" => false,
        _ => throw new ConfigException($"{key} must be true or false, not \"{value}\"."),
    };

    private static Dictionary<string, string> Group(Dictionary<string, Dictionary<string, string>> groups, string name)
    {
        if (!groups.TryGetValue(name, out var group))
        {
            groups[name] = group = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        return group;
    }

    /// <summary>Splits `layers.presentation.folder` into `presentation` and `folder`.</summary>
    private static bool TrySplit(string key, string prefix, out string name, out string rest)
    {
        name = rest = "";
        if (!key.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var tail = key.Substring(prefix.Length);
        var dot = tail.IndexOf('.');
        if (dot <= 0 || dot == tail.Length - 1)
        {
            throw new ConfigException($"ddd.{key} needs a name and a key, as in ddd.{prefix}<name>.<key>.");
        }

        name = tail.Substring(0, dot);
        rest = tail.Substring(dot + 1);
        return true;
    }

    private static Layer ResolveLayer(string name, Dictionary<string, string> given)
    {
        var defaults = DefaultLayers.FirstOrDefault(layer => layer.Name == name);
        var isDefault = defaults.Name is not null;
        var key = $"ddd.layers.{name}";

        var kinds = given.TryGetValue("kinds", out var kindsSetting) ? ParseList(kindsSetting).ToList() : (defaults.Kinds ?? []).ToList();
        if (given.TryGetValue("extra_kinds", out var extraKinds))
        {
            kinds.AddRange(ParseList(extraKinds));
        }

        List<string>? subfolders;
        if (given.TryGetValue("subfolders", out var subfoldersSetting))
        {
            subfolders = string.Equals(subfoldersSetting, Any, StringComparison.OrdinalIgnoreCase) ? null : ParseList(subfoldersSetting).ToList();
        }
        else
        {
            subfolders = isDefault && defaults.Subfolders is not null ? defaults.Subfolders.ToList() : null;
        }

        if (subfolders is not null && given.TryGetValue("extra_subfolders", out var extraSubfolders))
        {
            subfolders.AddRange(ParseList(extraSubfolders));
        }

        var folder = given.TryGetValue("folder", out var folderSetting) ? folderSetting : Capitalize(name);
        if (folder.Length == 0)
        {
            throw new ConfigException($"{key}.folder must not be empty.");
        }

        return new Layer(
            name,
            folder,
            ToNormalizedMap(kinds),
            subfolders is null ? null : ToNormalizedMap(subfolders));
    }

    private static Dictionary<string, string> ToNormalizedMap(IEnumerable<string> values)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var value in values)
        {
            var normalized = Names.Normalize(value);
            if (!map.ContainsKey(normalized))
            {
                map[normalized] = value;
            }
        }

        return map;
    }

    private static string Capitalize(string name) => name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);

    private static IReadOnlyList<string> DefaultFirstParty(string? assemblyName)
    {
        if (string.IsNullOrEmpty(assemblyName))
        {
            return [];
        }

        var dot = assemblyName!.IndexOf('.');
        return [dot < 0 ? assemblyName : assemblyName.Substring(0, dot)];
    }

    private static string? ResolveRoot(string? root, string? projectDir)
    {
        if (string.IsNullOrWhiteSpace(projectDir))
        {
            return root is null ? null : Names.TrimPath(root);
        }

        var project = projectDir!.Replace('\\', '/').TrimEnd('/');
        if (root is null)
        {
            var slash = project.LastIndexOf('/');
            return slash <= 0 ? null : project.Substring(0, slash);
        }

        var combined = Path.IsPathRooted(root) ? root : project + "/" + root;
        return Names.TrimPath(Names.CollapseDots(combined.Replace('\\', '/')));
    }
}
