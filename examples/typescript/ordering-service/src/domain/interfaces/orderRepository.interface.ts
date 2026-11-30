import type { OrderSnapshot } from "../contracts/order.contract.ts";

export interface IOrderRepository {
  findById(orderId: string): Promise<OrderSnapshot | null>;
  save(order: OrderSnapshot): Promise<void>;
}
