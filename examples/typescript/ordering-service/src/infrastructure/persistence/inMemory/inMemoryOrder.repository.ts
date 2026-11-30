import type { OrderSnapshot } from "../../../domain/contracts/order.contract.ts";
import type { IOrderRepository } from "../../../domain/interfaces/orderRepository.interface.ts";

export class InMemoryOrderRepository implements IOrderRepository {
  private readonly orders = new Map<string, OrderSnapshot>();

  findById(orderId: string): Promise<OrderSnapshot | null> {
    return Promise.resolve(this.orders.get(orderId) ?? null);
  }

  save(order: OrderSnapshot): Promise<void> {
    this.orders.set(order.id, order);
    return Promise.resolve();
  }
}
