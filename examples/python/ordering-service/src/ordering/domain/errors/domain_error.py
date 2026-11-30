"""Domain errors with stable codes."""

from __future__ import annotations


class DomainError(Exception):
    code = "DOMAIN_ERROR"


class OrderNotFoundError(DomainError):
    code = "ORDER_NOT_FOUND"

    def __init__(self, order_id: str) -> None:
        super().__init__(f"Order {order_id} was not found.")


class InvalidOrderError(DomainError):
    code = "INVALID_ORDER"
