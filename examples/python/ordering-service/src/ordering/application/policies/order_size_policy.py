from __future__ import annotations

from ordering.domain.contracts.order_contract import PlaceOrderRequest
from ordering.domain.errors.domain_error import InvalidOrderError

MAX_LINES_PER_ORDER = 50


def assert_order_size(request: PlaceOrderRequest) -> None:
    if len(request.lines) > MAX_LINES_PER_ORDER:
        raise InvalidOrderError(f"An order can have at most {MAX_LINES_PER_ORDER} lines.")
