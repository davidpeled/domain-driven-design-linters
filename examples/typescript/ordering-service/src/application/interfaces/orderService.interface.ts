import type { OrderSnapshot, PlaceOrderRequest } from "../../domain/contracts/order.contract.ts";

export interface IOrderService {
  place(request: PlaceOrderRequest): Promise<OrderSnapshot>;
  cancel(orderId: string): Promise<OrderSnapshot>;
  get(orderId: string): Promise<OrderSnapshot>;
}
