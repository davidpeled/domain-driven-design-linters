import { OrderStatus, type OrderLine, type OrderSnapshot } from "../contracts/order.contract.ts";
import { InvalidOrderError } from "../errors/domain.error.ts";
import { Money } from "./money.valueObject.ts";

/** The Order aggregate: the only way to create or change an order. */
export class Order {
  private readonly snapshot: OrderSnapshot;

  private constructor(snapshot: OrderSnapshot) {
    this.snapshot = snapshot;
  }

  static place(
    id: string,
    customerId: string,
    lines: readonly OrderLine[],
    placedAt: string,
  ): Order {
    if (lines.length === 0) throw new InvalidOrderError("An order needs at least one line.");
    if (lines.some((line) => line.quantity <= 0))
      throw new InvalidOrderError("Quantities must be positive.");
    return new Order({ id, customerId, lines, status: OrderStatus.Placed, placedAt });
  }

  static restore(snapshot: OrderSnapshot): Order {
    return new Order(snapshot);
  }

  cancel(): Order {
    if (this.snapshot.status === OrderStatus.Cancelled)
      throw new InvalidOrderError("The order is already cancelled.");
    return new Order({ ...this.snapshot, status: OrderStatus.Cancelled });
  }

  total(): Money {
    return this.snapshot.lines.reduce(
      (sum, line) => sum.add(Money.ofCents(line.unitPriceCents).times(line.quantity)),
      Money.ofCents(0),
    );
  }

  toSnapshot(): OrderSnapshot {
    return this.snapshot;
  }
}
