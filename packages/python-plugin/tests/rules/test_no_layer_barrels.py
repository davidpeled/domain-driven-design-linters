from __future__ import annotations

import pytest

from tests.conftest import Project


@pytest.mark.parametrize(
    ("path", "source"),
    [
        ("src/app/domain/__init__.py", ""),
        ("src/app/domain/model/__init__.py", '"""Docs."""\n__all__: list[str] = []'),
        ("src/app/domain/model/__init__.py", "from __future__ import annotations"),
        (
            "src/app/__init__.py",
            "from app.domain.model.order_entity import Order",
        ),  # not in a layer
        ("src/app/domain/model/order_entity.py", "from .money_value_object import Money"),
    ],
)
def test_valid(project: Project, path: str, source: str) -> None:
    assert "DDD008" not in project.codes(path, source)


def test_invalid(project: Project) -> None:
    source = """
    from .order_entity import Order
    import app.domain.model.money_value_object
    __all__ = ["Order"]
    """
    problems = project.problems("src/app/domain/model/__init__.py", source)
    assert [(p.code, p.line) for p in problems] == [("DDD008", 2), ("DDD008", 3)]
    assert "Keep domain/model/__init__.py free of imports" in problems[0].message
