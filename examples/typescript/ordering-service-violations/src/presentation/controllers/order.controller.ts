// expect: ddd/depend-on-ports
// Controllers depend on the service's port, not on the concrete class.
import type { OrderService } from "../../application/services/order.service.js";

export class OrderController {
  constructor(private readonly orders: OrderService) {}
}
