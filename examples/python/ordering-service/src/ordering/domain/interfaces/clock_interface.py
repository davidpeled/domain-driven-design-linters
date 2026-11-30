from __future__ import annotations

from typing import Protocol


class Clock(Protocol):
    def now(self) -> str:
        """The current instant as an ISO-8601 string."""
        ...
