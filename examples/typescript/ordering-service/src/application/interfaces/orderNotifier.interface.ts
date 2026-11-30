import type { OrderSnapshot } from "../../domain/contracts/order.contract.ts";

/** Use-case side effect: tell the outside world an order changed. */
export interface IOrderNotifier {
  orderChanged(order: OrderSnapshot): Promise<void>;
}
