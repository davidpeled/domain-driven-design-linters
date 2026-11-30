from __future__ import annotations

from uuid import uuid4

from ordering.domain.interfaces.id_generator_interface import IdGenerator


class UuidIdGeneratorAdapter(IdGenerator):
    def next(self) -> str:
        return str(uuid4())
