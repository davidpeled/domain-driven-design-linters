from __future__ import annotations

import pytest

from tests.conftest import Project

ENTITY = "src/app/domain/model/order_entity.py"


@pytest.mark.parametrize(
    "source",
    [
        "from __future__ import annotations",
        "from dataclasses import dataclass\nfrom enum import StrEnum\nfrom typing import Protocol",
        "from collections.abc import Sequence",
        "import datetime\nfrom decimal import Decimal\nfrom uuid import UUID",
        "from .money_value_object import Money",
        "from app.domain.errors.domain_error import DomainError",
    ],
)
def test_valid(project: Project, source: str) -> None:
    assert project.codes(ENTITY, source) == []


@pytest.mark.parametrize(
    ("source", "name", "what"),
    [
        ("from sqlalchemy.orm import Mapped", "sqlalchemy.orm", "package"),
        ("import pydantic", "pydantic", "package"),
        ("import os", "os", "standard-library module"),
        ("from collections import OrderedDict", "collections", "standard-library module"),
        ("import logging", "logging", "standard-library module"),
    ],
)
def test_invalid(project: Project, source: str, name: str, what: str) -> None:
    problems = project.problems(ENTITY, source)
    assert [p.code for p in problems] == ["DDD004"]
    assert f'{what} "{name}" is not on its allow-list' in problems[0].message


def test_other_layers_are_not_checked_by_default(project: Project) -> None:
    assert project.codes("src/app/application/services/x_service.py", "import requests") == []


def test_options(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.rules.no-framework-in-domain]
        layers = ["domain", "application"]
        allow = ["pydantic", "attrs.*"]
        allow_stdlib = ["json"]
        allow_type_checking_imports = true
        """
    )
    source = """
    import json
    import pydantic.fields
    import attrs
    from typing import TYPE_CHECKING
    if TYPE_CHECKING:
        import sqlalchemy
    """
    assert project.codes(ENTITY, source) == []
    assert project.codes("src/app/application/policies/x_policy.py", "import requests") == [
        "DDD004"
    ]


def test_stdlib_replaces_the_default(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.rules.no-framework-in-domain]
        stdlib = ["typing"]
        """
    )
    assert project.codes(ENTITY, "import dataclasses") == ["DDD004"]
