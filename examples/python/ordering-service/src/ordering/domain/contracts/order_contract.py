"""Data shapes that cross layer boundaries."""

from __future__ import annotations

from dataclasses import dataclass
from enum import StrEnum


class OrderStatus(StrEnum):
    PLACED = "placed"
    CANCELLED = "cancelled"


@dataclass(frozen=True)
class OrderLine:
    sku: str
    quantity: int
    unit_price_cents: int


@dataclass(frozen=True)
class OrderSnapshot:
    id: str
    customer_id: str
    lines: tuple[OrderLine, ...]
    status: OrderStatus
    placed_at: str


@dataclass(frozen=True)
class PlaceOrderRequest:
    customer_id: str
    lines: tuple[OrderLine, ...]
