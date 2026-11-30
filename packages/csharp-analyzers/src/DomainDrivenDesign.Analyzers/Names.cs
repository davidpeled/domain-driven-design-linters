using System.Collections.Generic;
using System.Text;

namespace DomainDrivenDesign.Analyzers;

/// <summary>Name helpers shared by settings and classification.</summary>
internal static class Names
{
    /// <summary>Lower-cases and drops `-`, `_` and `.`, so `UseCases`, `use_cases` and `use-cases` compare equal.</summary>
    public static string Normalize(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (character is not ('-' or '_' or '.'))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }

    /// <summary>Splits a PascalCase name into words: `HTTPServerBuilder` gives `HTTP`, `Server`, `Builder`.</summary>
    public static List<string> SplitWords(string name)
    {
        var words = new List<string>();
        var start = 0;
        for (var index = 1; index < name.Length; index++)
        {
            var previous = name[index - 1];
            var current = name[index];
            var next = index + 1 < name.Length ? name[index + 1] : '\0';
            var boundary =
                (char.IsUpper(current) && (char.IsLower(previous) || char.IsDigit(previous))) ||
                (char.IsUpper(current) && char.IsUpper(previous) && char.IsLower(next)) ||
                current == '_';
            if (boundary)
            {
                AddWord(words, name, start, index);
                start = current == '_' ? index + 1 : index;
            }
        }

        AddWord(words, name, start, name.Length);
        return words;
    }

    private static void AddWord(List<string> words, string name, int start, int end)
    {
        var word = name.Substring(start, end - start).Trim('_');
        if (word.Length > 0)
        {
            words.Add(word);
        }
    }

    /// <summary>`a` or `an`, for messages.</summary>
    public static string Article(string word) =>
        word.Length > 0 && "AEIOUaeiou".IndexOf(word[0]) >= 0 ? "an" : "a";

    /// <summary>Uses `/` separators and drops a trailing separator.</summary>
    public static string TrimPath(string path)
    {
        var trimmed = path.Replace('\\', '/');
        return trimmed.Length > 1 ? trimmed.TrimEnd('/') : trimmed;
    }

    /// <summary>Resolves `.` and `..` segments without touching the file system.</summary>
    public static string CollapseDots(string path)
    {
        var parts = new List<string>();
        foreach (var part in path.Split('/'))
        {
            if (part == ".")
            {
                continue;
            }

            if (part == ".." && parts.Count > 1)
            {
                parts.RemoveAt(parts.Count - 1);
                continue;
            }

            parts.Add(part);
        }

        return string.Join("/", parts);
    }
}
