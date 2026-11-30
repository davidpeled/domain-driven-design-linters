from __future__ import annotations

from dataclasses import replace

from ordering.domain.contracts.order_contract import OrderLine, OrderSnapshot, OrderStatus
from ordering.domain.errors.domain_error import InvalidOrderError
from ordering.domain.model.money_value_object import Money


class Order:
    """The Order aggregate: the only way to create or change an order."""

    def __init__(self, snapshot: OrderSnapshot) -> None:
        self._snapshot = snapshot

    @classmethod
    def place(
        cls, order_id: str, customer_id: str, lines: tuple[OrderLine, ...], placed_at: str
    ) -> Order:
        if not lines:
            raise InvalidOrderError("An order needs at least one line.")
        if any(line.quantity <= 0 for line in lines):
            raise InvalidOrderError("Quantities must be positive.")
        return cls(OrderSnapshot(order_id, customer_id, lines, OrderStatus.PLACED, placed_at))

    def cancel(self) -> Order:
        if self._snapshot.status is OrderStatus.CANCELLED:
            raise InvalidOrderError("The order is already cancelled.")
        return Order(replace(self._snapshot, status=OrderStatus.CANCELLED))

    def total(self) -> Money:
        total = Money(0)
        for line in self._snapshot.lines:
            total = total.add(Money(line.unit_price_cents).times(line.quantity))
        return total

    def to_snapshot(self) -> OrderSnapshot:
        return self._snapshot
