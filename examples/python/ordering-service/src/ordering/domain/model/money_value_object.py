from __future__ import annotations

from dataclasses import dataclass

from ordering.domain.errors.domain_error import InvalidOrderError


@dataclass(frozen=True)
class Money:
    cents: int

    def __post_init__(self) -> None:
        if self.cents < 0:
            raise InvalidOrderError("Amounts are whole, non-negative cents.")

    def add(self, other: Money) -> Money:
        return Money(self.cents + other.cents)

    def times(self, quantity: int) -> Money:
        return Money(self.cents * quantity)
