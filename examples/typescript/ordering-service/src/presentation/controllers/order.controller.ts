import type { OrderSnapshot } from "../../domain/contracts/order.contract.ts";
import type { IOrderService } from "../../application/interfaces/orderService.interface.ts";
import { parsePlaceOrderRequest } from "../schemas/placeOrder.schema.ts";

/** Translates HTTP input into use-case calls. No business rules here. */
export class OrderController {
  private readonly orders: IOrderService;

  constructor(orders: IOrderService) {
    this.orders = orders;
  }

  place(body: unknown): Promise<OrderSnapshot> {
    return this.orders.place(parsePlaceOrderRequest(body));
  }

  get(orderId: string): Promise<OrderSnapshot> {
    return this.orders.get(orderId);
  }

  cancel(orderId: string): Promise<OrderSnapshot> {
    return this.orders.cancel(orderId);
  }
}
