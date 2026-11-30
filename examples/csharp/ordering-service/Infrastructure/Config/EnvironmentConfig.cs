using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ordering.Infrastructure.Config;

public sealed record EnvironmentConfig(int Port)
{
    public const int DefaultPort = 3000;

    public static EnvironmentConfig Read(IReadOnlyDictionary<string, string?> environment)
    {
        var raw = environment.TryGetValue("PORT", out var value) && value is not null
            ? value
            : DefaultPort.ToString(CultureInfo.InvariantCulture);
        if (!int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var port) || port <= 0)
        {
            throw new InvalidOperationException($"PORT must be a positive integer, got \"{raw}\".");
        }

        return new EnvironmentConfig(port);
    }
}
