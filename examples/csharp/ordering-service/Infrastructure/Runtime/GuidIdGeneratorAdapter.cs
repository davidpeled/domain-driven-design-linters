using System;
using Ordering.Domain.Interfaces;

namespace Ordering.Infrastructure.Runtime;

public sealed class GuidIdGeneratorAdapter : IIdGenerator
{
    public string Next() => Guid.NewGuid().ToString();
}
