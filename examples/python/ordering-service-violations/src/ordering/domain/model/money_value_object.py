# expect: DDD004
# An ORM in the domain ties the model to a database.
from dataclasses import dataclass

from sqlalchemy.orm import Mapped


@dataclass(frozen=True)
class Money:
    cents: Mapped[int]
