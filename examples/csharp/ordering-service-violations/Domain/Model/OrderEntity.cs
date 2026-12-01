// expect: DDD003
// The domain must not know about infrastructure.
using Ordering.Infrastructure.Persistence;

namespace Ordering.Domain.Model;

public sealed class Order(PostgresOrderRepository repository)
{
    public PostgresOrderRepository Repository { get; } = repository;
}
