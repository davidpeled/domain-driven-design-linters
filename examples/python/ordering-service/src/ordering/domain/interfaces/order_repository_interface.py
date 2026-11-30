from __future__ import annotations

from typing import Protocol

from ordering.domain.contracts.order_contract import OrderSnapshot


class OrderRepository(Protocol):
    def find_by_id(self, order_id: str) -> OrderSnapshot | None: ...

    def save(self, order: OrderSnapshot) -> None: ...
