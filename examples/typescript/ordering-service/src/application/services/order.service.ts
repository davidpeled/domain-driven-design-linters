import type { OrderSnapshot, PlaceOrderRequest } from "../../domain/contracts/order.contract.ts";
import { OrderNotFoundError } from "../../domain/errors/domain.error.ts";
import type { IClock } from "../../domain/interfaces/clock.interface.ts";
import type { IIdGenerator } from "../../domain/interfaces/idGenerator.interface.ts";
import type { IOrderRepository } from "../../domain/interfaces/orderRepository.interface.ts";
import { Order } from "../../domain/model/order.entity.ts";
import type { IOrderNotifier } from "../interfaces/orderNotifier.interface.ts";
import type { IOrderService } from "../interfaces/orderService.interface.ts";
import { assertOrderSize } from "../policies/orderSize.policy.ts";

export class OrderService implements IOrderService {
  private readonly orders: IOrderRepository;
  private readonly notifier: IOrderNotifier;
  private readonly clock: IClock;
  private readonly ids: IIdGenerator;

  constructor(
    orders: IOrderRepository,
    notifier: IOrderNotifier,
    clock: IClock,
    ids: IIdGenerator,
  ) {
    this.orders = orders;
    this.notifier = notifier;
    this.clock = clock;
    this.ids = ids;
  }

  async place(request: PlaceOrderRequest): Promise<OrderSnapshot> {
    assertOrderSize(request);
    const order = Order.place(this.ids.next(), request.customerId, request.lines, this.clock.now());
    return this.commit(order);
  }

  async cancel(orderId: string): Promise<OrderSnapshot> {
    return this.commit((await this.load(orderId)).cancel());
  }

  async get(orderId: string): Promise<OrderSnapshot> {
    return (await this.load(orderId)).toSnapshot();
  }

  private async load(orderId: string): Promise<Order> {
    const snapshot = await this.orders.findById(orderId);
    if (!snapshot) throw new OrderNotFoundError(orderId);
    return Order.restore(snapshot);
  }

  private async commit(order: Order): Promise<OrderSnapshot> {
    const snapshot = order.toSnapshot();
    await this.orders.save(snapshot);
    await this.notifier.orderChanged(snapshot);
    return snapshot;
  }
}
