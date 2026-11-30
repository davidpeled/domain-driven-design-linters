from __future__ import annotations

from typing import Protocol

from ordering.domain.contracts.order_contract import OrderSnapshot, PlaceOrderRequest


class OrderService(Protocol):
    def place(self, request: PlaceOrderRequest) -> OrderSnapshot: ...

    def cancel(self, order_id: str) -> OrderSnapshot: ...

    def get(self, order_id: str) -> OrderSnapshot: ...
