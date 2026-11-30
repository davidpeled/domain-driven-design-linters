from __future__ import annotations

import pytest

from tests.conftest import Project

CONTROLLER = "src/app/presentation/controllers/order_controller.py"


@pytest.mark.parametrize(
    "source",
    [
        "from app.application.interfaces.order_service_interface import OrderService",
        "from app.domain.model.order_entity import Order",
        "from app.presentation.schemas.order_schema import parse",
        "from app.application.policies.size_policy import check",
        "import requests",
    ],
)
def test_valid(project: Project, source: str) -> None:
    assert project.codes(CONTROLLER, source) == []


@pytest.mark.parametrize(
    ("path", "source", "kind"),
    [
        (CONTROLLER, "from app.application.services.order_service import X", "service"),
        (
            CONTROLLER,
            "from typing import TYPE_CHECKING\n"
            "if TYPE_CHECKING:\n"
            "    from app.application.services.order_service import X",
            "service",
        ),
        (
            "src/app/application/services/order_service.py",
            "from .pricing_service import PricingService",
            "service",
        ),
        (
            "src/app/application/services/order_service.py",
            "from app.application.strategies.discount_strategy import X",
            "strategy",
        ),
    ],
)
def test_invalid(project: Project, path: str, source: str, kind: str) -> None:
    problems = [p for p in project.problems(path, source) if p.code == "DDD006"]
    assert len(problems) == 1
    assert f"not the concrete {kind}" in problems[0].message


def test_infrastructure_is_not_checked_by_default(project: Project) -> None:
    source = "from app.infrastructure.db.sql_repository import SqlRepository"
    assert "DDD006" not in project.codes("src/app/infrastructure/db/unit_adapter.py", source)


def test_options(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.rules.depend-on-ports]
        layers = ["presentation"]
        kinds = ["policy"]
        """
    )
    assert project.codes(CONTROLLER, "from app.application.services.order_service import X") == []
    assert project.codes(CONTROLLER, "from app.application.policies.size_policy import X") == [
        "DDD006"
    ]
