// expect: DDD005
// An adapter that implements no port: callers can only depend on the concrete class.
using System;

namespace Ordering.Infrastructure.Runtime;

public sealed class SystemClockAdapter
{
    public DateTimeOffset Now() => DateTimeOffset.UtcNow;
}
