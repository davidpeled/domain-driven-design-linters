# expect: DDD005
# An adapter that implements no port: callers can only depend on the concrete class.
from datetime import UTC, datetime


class SystemClockAdapter:
    def now(self) -> str:
        return datetime.now(UTC).isoformat()
