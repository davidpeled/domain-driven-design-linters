from __future__ import annotations

import pytest

from tests.conftest import Project


@pytest.mark.parametrize(
    "path",
    [
        "src/app/presentation/controllers/order_controller.py",
        "src/app/domain/model/money_value_object.py",
        "src/app/infrastructure/health/db_health_check.py",
        "src/app/infrastructure/strategies/jwt_strategy.py",
        "src/app/application/strategies/pricing_strategy.py",
        "src/app/domain/constants.py",
        "src/app/domain/model/order.py",  # no kind: never reported
        "src/app/bootstrap/order_controller.py",  # outside the layers
        "src/app/application/services/test_order_controller.py",  # a test
        "src/app/application/tests/order_controller.py",  # under tests/
    ],
)
def test_valid(project: Project, path: str) -> None:
    assert "DDD001" not in project.codes(path)


@pytest.mark.parametrize(
    ("path", "expected"),
    [
        ("src/app/application/order_controller.py", "belongs in presentation/, not application/"),
        ("src/app/domain/model/postgres_order_repository.py", "belongs in infrastructure/"),
        ("src/app/presentation/views/order_mapper_entity.py", "belongs in domain/"),
        ("src/app/domain/model/pricing_strategy.py", "application/ or infrastructure/"),
    ],
)
def test_invalid(project: Project, path: str, expected: str) -> None:
    problems = [p for p in project.problems(path) if p.code == "DDD001"]
    assert len(problems) == 1
    assert (problems[0].line, problems[0].col) == (1, 0)
    assert expected in problems[0].message


def test_extra_kinds_move_a_kind(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.layers.application]
        extra_kinds = ["controller"]
        """
    )
    assert "DDD001" not in project.codes("src/app/application/order_controller.py")


def test_renamed_layer_folder(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.layers.presentation]
        folder = "api"
        """
    )
    assert "DDD001" not in project.codes("src/app/api/controllers/order_controller.py")
    problems = project.problems("src/app/domain/model/order_controller.py")
    assert any("belongs in api/" in p.message for p in problems)
