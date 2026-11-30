from __future__ import annotations

from typing import Protocol

from ordering.domain.contracts.order_contract import OrderSnapshot


class OrderNotifier(Protocol):
    """Use-case side effect: tell the outside world an order changed."""

    def order_changed(self, order: OrderSnapshot) -> None: ...
