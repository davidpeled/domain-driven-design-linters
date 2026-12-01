using System;
using System.Globalization;
using Ordering.Domain.Interfaces;

namespace Ordering.Infrastructure.Runtime;

public sealed class SystemClockAdapter(TimeProvider time) : IClock
{
    public string Now() => time.GetUtcNow().ToString("O", CultureInfo.InvariantCulture);
}
