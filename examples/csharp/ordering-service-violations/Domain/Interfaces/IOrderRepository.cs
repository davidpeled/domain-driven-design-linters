// expect: DDD007
// A port with an implementation in it.
namespace Ordering.Domain.Interfaces;

public interface IOrderRepository
{
    string? FindById(string orderId);

    string FindOrThrow(string orderId) => FindById(orderId) ?? throw new System.InvalidOperationException("not found");
}
