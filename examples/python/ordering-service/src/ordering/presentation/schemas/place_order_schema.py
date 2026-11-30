"""Validates untrusted request bodies."""

from __future__ import annotations

from ordering.domain.contracts.order_contract import OrderLine, PlaceOrderRequest
from ordering.domain.errors.domain_error import InvalidOrderError


def _parse_line(value: object) -> OrderLine:
    if not isinstance(value, dict):
        raise InvalidOrderError("Each line must be an object.")
    sku, quantity, price = value.get("sku"), value.get("quantity"), value.get("unitPriceCents")
    if not isinstance(sku, str) or not isinstance(quantity, int) or not isinstance(price, int):
        raise InvalidOrderError("A line needs sku (string), quantity and unitPriceCents (integers).")
    return OrderLine(sku=sku, quantity=quantity, unit_price_cents=price)


def parse_place_order_request(body: object) -> PlaceOrderRequest:
    if (
        not isinstance(body, dict)
        or not isinstance(body.get("customerId"), str)
        or not isinstance(body.get("lines"), list)
    ):
        raise InvalidOrderError("Expected { customerId: string, lines: [...] }.")
    return PlaceOrderRequest(
        customer_id=body["customerId"], lines=tuple(_parse_line(line) for line in body["lines"])
    )
