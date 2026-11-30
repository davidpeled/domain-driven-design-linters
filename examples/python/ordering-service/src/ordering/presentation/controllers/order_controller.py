from __future__ import annotations

from ordering.application.interfaces.order_service_interface import OrderService
from ordering.domain.contracts.order_contract import OrderSnapshot
from ordering.presentation.schemas.place_order_schema import parse_place_order_request


class OrderController:
    """Translates HTTP input into use-case calls. No business rules here."""

    def __init__(self, orders: OrderService) -> None:
        self._orders = orders

    def place(self, body: object) -> OrderSnapshot:
        return self._orders.place(parse_place_order_request(body))

    def get(self, order_id: str) -> OrderSnapshot:
        return self._orders.get(order_id)

    def cancel(self, order_id: str) -> OrderSnapshot:
        return self._orders.cancel(order_id)
