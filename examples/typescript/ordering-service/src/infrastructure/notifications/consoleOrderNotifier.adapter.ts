import type { IOrderNotifier } from "../../application/interfaces/orderNotifier.interface.ts";
import type { OrderSnapshot } from "../../domain/contracts/order.contract.ts";

export class ConsoleOrderNotifierAdapter implements IOrderNotifier {
  orderChanged(order: OrderSnapshot): Promise<void> {
    console.log(`order ${order.id} is ${order.status}`);
    return Promise.resolve();
  }
}
