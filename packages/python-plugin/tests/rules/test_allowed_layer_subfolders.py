from __future__ import annotations

import pytest

from tests.conftest import Project


@pytest.mark.parametrize(
    "path",
    [
        "src/app/domain/model/order_entity.py",
        "src/app/domain/order.py",
        "src/app/domain/__init__.py",
        "src/app/application/use_cases/place_order_use_case.py",
        "src/app/application/useCases/place_order_use_case.py",  # casing is not enforced
        "src/app/infrastructure/anything/goes/here_adapter.py",
        "src/app/presentation/http_server_builder.py",
    ],
)
def test_valid(project: Project, path: str) -> None:
    assert "DDD002" not in project.codes(path)


def test_invalid(project: Project) -> None:
    problems = project.problems("src/app/domain/utils/slug.py")
    assert [p.code for p in problems] == ["DDD002"]
    assert "domain/utils/ is not an allowed folder in domain/" in problems[0].message


def test_extra_and_any_subfolders(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.layers.domain]
        extra_subfolders = ["policies"]

        [tool.ddd.layers.presentation]
        subfolders = "any"

        [tool.ddd.layers.application]
        subfolders = []
        """
    )
    assert project.codes("src/app/domain/policies/discount_policy_entity.py") == []
    assert project.codes("src/app/presentation/graphql/order_schema.py") == []
    problems = project.problems("src/app/application/services/order_service.py", "")
    assert any(p.code == "DDD002" and "Allowed: none" in p.message for p in problems)


def test_new_layer(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.layers.reporting]
        kinds = ["report"]
        subfolders = ["reports"]
        """
    )
    assert project.codes("src/app/reporting/reports/sales_report.py") == []
    assert project.codes("src/app/reporting/other/sales_report.py") == ["DDD002"]
    assert project.codes("src/app/domain/model/sales_report.py") == ["DDD001"]


def test_disabled_layer(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.layers]
        presentation = false
        """
    )
    assert project.codes("src/app/presentation/whatever/thing_entity.py") == []
