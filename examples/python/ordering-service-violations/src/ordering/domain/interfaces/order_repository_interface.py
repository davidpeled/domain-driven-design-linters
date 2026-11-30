# expect: DDD007
# A port with an implementation in it.
from typing import Protocol


class OrderRepository(Protocol):
    def find_by_id(self, order_id: str) -> dict[str, str] | None: ...


def default_repository() -> OrderRepository:
    raise RuntimeError("not configured")
