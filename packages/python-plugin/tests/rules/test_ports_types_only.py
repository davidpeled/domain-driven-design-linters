from __future__ import annotations

import sys

import pytest

from tests.conftest import Project

PORT = "src/app/domain/interfaces/clock_interface.py"

VALID = [
    '"""Module docstring."""\nfrom __future__ import annotations\nimport datetime',
    "__all__ = ['Clock']\n__all__: list[str] = []",
    """
    from typing import Protocol
    class Clock(Protocol):
        '''Docstring.'''
        zone: str
        def now(self) -> str: ...
        async def later(self) -> str:
            '''Docs.'''
            raise NotImplementedError
        def other(self) -> None:
            pass
        def another(self) -> None:
            raise NotImplementedError()
    """,
    """
    from abc import ABC, abstractmethod
    class Clock(ABC):
        @abstractmethod
        def now(self) -> str: ...
    """,
    """
    from typing import TypeAlias, TypeVar, NewType, ParamSpec
    T = TypeVar("T")
    P = ParamSpec("P")
    OrderId = NewType("OrderId", str)
    Json: TypeAlias = dict[str, object]
    declared: int
    """,
    """
    from dataclasses import dataclass
    from typing import NamedTuple, TypedDict
    @dataclass(frozen=True)
    class Request:
        '''Shape.'''
        id: str
        limit: int = 10
    class Row(TypedDict):
        id: str
    class Pair(NamedTuple):
        a: int
        b: int = 0
    """,
    """
    from typing import TYPE_CHECKING, TypeGuard
    if TYPE_CHECKING:
        from app.domain.model.order_entity import Order
    def is_order(value: object) -> TypeGuard[Order]:
        return True
    """,
]


@pytest.mark.parametrize("source", VALID)
def test_valid(project: Project, source: str) -> None:
    assert project.codes(PORT, source) == []


@pytest.mark.skipif(sys.version_info < (3, 12), reason="`type` statements need Python 3.12")
def test_type_statement(project: Project) -> None:
    assert project.codes(PORT, "type Json = dict[str, object]") == []


@pytest.mark.parametrize(
    ("source", "lines"),
    [
        ("def helper() -> None:\n    pass", [1]),
        ("DEFAULT_ZONE = 'UTC'", [1]),
        ("class Clock:\n    pass", [1]),
        ("class Failed(Exception): ...", [1]),
        (
            "from typing import Protocol\n"
            "class Clock(Protocol):\n"
            "    def now(self) -> str:\n"
            "        return 'x'",
            [3],
        ),
        ("from typing import Protocol\nclass Clock(Protocol):\n    zone: str = 'UTC'", [3]),
        (
            "from dataclasses import dataclass\n"
            "@dataclass\n"
            "class R:\n"
            "    id: str\n"
            "    def go(self) -> None: ...",
            [5],
        ),
        ("from typing import TYPE_CHECKING\nif TYPE_CHECKING:\n    X = 1", [3]),
        ("if True:\n    pass", [1]),
        ("print('side effect')", [1]),
    ],
)
def test_invalid(project: Project, source: str, lines: list[int]) -> None:
    assert project.lines(PORT, source, "DDD007") == lines


def test_kind_suffix_marks_a_port_outside_interfaces(project: Project) -> None:
    assert project.codes("src/app/application/services/clock_interface.py", "X = 1") == ["DDD007"]
    assert project.codes("src/app/domain/model/clock.py", "X = 1") == []


def test_type_guards_can_be_disallowed(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.rules.ports-types-only]
        allow_type_guards = false
        """
    )
    source = "from typing import TypeIs\ndef is_x(v: object) -> TypeIs[int]:\n    return True"
    assert project.codes(PORT, source) == ["DDD007"]
