from __future__ import annotations

from datetime import UTC, datetime

from ordering.domain.interfaces.clock_interface import Clock


class SystemClockAdapter(Clock):
    def now(self) -> str:
        return datetime.now(UTC).isoformat()
