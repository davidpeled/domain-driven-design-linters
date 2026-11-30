from __future__ import annotations

import pytest

from tests.conftest import Project

SERVICE = "src/app/application/services/order_service.py"


@pytest.mark.parametrize(
    ("path", "source"),
    [
        (
            "src/app/domain/model/order_entity.py",
            "from app.domain.model.money_value_object import Money",
        ),
        ("src/app/domain/model/order_entity.py", "from .money_value_object import Money"),
        ("src/app/domain/model/order_entity.py", "from ..errors import domain_error"),
        ("src/app/domain/model/order_entity.py", "import app.domain.errors.domain_error"),
        (
            "src/app/application/policies/size_policy.py",
            "from app.domain.contracts.order_contract import X",
        ),
        (
            "src/app/infrastructure/notify/console_adapter.py",
            "from app.application.interfaces.notifier_interface import Notifier",
        ),
        (
            "src/app/infrastructure/notify/console_adapter.py",
            "from app.application import interfaces",
        ),
        (
            "src/app/presentation/controllers/order_controller.py",
            "from app.application.interfaces.order_service_interface import OrderService",
        ),
        ("src/app/domain/model/order_entity.py", "import os\nimport requests"),
        ("src/app/domain/model/order_entity.py", "from app import settings"),  # outside the layers
    ],
)
def test_valid(project: Project, path: str, source: str) -> None:
    assert "DDD003" not in project.codes(path, source)


@pytest.mark.parametrize(
    ("path", "source", "to"),
    [
        (
            "src/app/domain/model/order_entity.py",
            "from app.infrastructure.persistence.sql_repository import SqlRepository",
            "infrastructure/persistence/",
        ),
        (
            "src/app/domain/model/order_entity.py",
            "from ...application.services import order_service",
            "application/",
        ),
        (
            "src/app/application/services/order_service.py",
            "from app.presentation.schemas.order_schema import OrderSchema",
            "presentation/schemas/",
        ),
        (
            "src/app/infrastructure/persistence/sql_repository.py",
            "from app.application.services.order_service import OrderService",
            "application/services/",
        ),
        (
            "src/app/presentation/controllers/order_controller.py",
            "import app.infrastructure.config.env_config as env",
            "infrastructure/config/",
        ),
        (
            "src/app/domain/model/order_entity.py",
            "def later():\n    from app.application.policies import size_policy",
            "application/",
        ),
    ],
)
def test_invalid(project: Project, path: str, source: str, to: str) -> None:
    problems = [p for p in project.problems(path, source) if p.code == "DDD003"]
    assert len(problems) == 1
    assert f"must not import from {to}" in problems[0].message


def test_submodule_imports_resolve_to_the_module(project: Project) -> None:
    project.write("src/app/application/services/order_service.py")
    project.write("src/app/application/services/__init__.py")
    source = "from app.application.services import order_service"
    problems = project.problems("src/app/domain/model/order_entity.py", source)
    assert [p.code for p in problems] == ["DDD003"]


def test_one_problem_per_statement_and_target(project: Project) -> None:
    source = "from app.infrastructure.db_adapter import A, B, C"
    assert project.codes("src/app/domain/model/order_entity.py", source) == ["DDD003"]


def test_type_checking_imports_count_unless_ignored(project: Project) -> None:
    source = """
    from typing import TYPE_CHECKING
    if TYPE_CHECKING:
        from app.infrastructure.db_adapter import DbAdapter
    """
    assert project.codes("src/app/domain/model/order_entity.py", source) == ["DDD003"]
    project.configure(
        """
        [tool.ddd.rules.layer-imports]
        ignore_type_checking_imports = true
        """
    )
    assert project.codes("src/app/domain/model/order_entity.py") == []


def test_allow_option(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.rules.layer-imports.allow]
        domain = ["domain", "application/interfaces"]
        """
    )
    source = "from app.application.interfaces.x_interface import X"
    assert project.codes("src/app/domain/model/order_entity.py", source) == []
    source = "from app.application.services.x_service import X"
    assert project.codes("src/app/domain/model/order_entity.py", source) == ["DDD003"]


def test_invalid_allow_entry(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.rules.layer-imports.allow]
        domain = "domain"
        """
    )
    problems = project.problems("src/app/domain/model/order_entity.py", "")
    assert [p.code for p in problems] == ["DDD000"]


def test_unlisted_layer_is_not_checked(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.layers.reporting]
        kinds = ["report"]
        """
    )
    source = "from app.infrastructure.db_adapter import DbAdapter"
    assert project.codes("src/app/reporting/sales_report.py", source) == []
    assert SERVICE
