from __future__ import annotations

from ordering.domain.contracts.order_contract import OrderSnapshot
from ordering.domain.interfaces.order_repository_interface import OrderRepository


class InMemoryOrderRepository(OrderRepository):
    def __init__(self) -> None:
        self._orders: dict[str, OrderSnapshot] = {}

    def find_by_id(self, order_id: str) -> OrderSnapshot | None:
        return self._orders.get(order_id)

    def save(self, order: OrderSnapshot) -> None:
        self._orders[order.id] = order
