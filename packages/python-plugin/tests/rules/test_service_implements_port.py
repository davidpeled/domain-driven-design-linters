from __future__ import annotations

import pytest

from tests.conftest import Project

SERVICE = "src/app/application/services/order_service.py"


@pytest.mark.parametrize(
    "source",
    [
        """
        from app.application.interfaces.order_service_interface import OrderService
        class DefaultOrderService(OrderService): ...
        """,
        """
        from ..interfaces.order_service_interface import OrderService as Port
        class DefaultOrderService(Port): ...
        """,
        """
        from app.application.interfaces import order_service_interface as ports
        class DefaultOrderService(ports.OrderService): ...
        """,
        """
        import app.application.interfaces.order_service_interface
        class DefaultOrderService(
            app.application.interfaces.order_service_interface.OrderService
        ): ...
        """,
        """
        from typing import Generic, TypeVar
        from app.domain.interfaces.repository_interface import Repository
        T = TypeVar("T")
        class DefaultOrderService(Repository[T], Generic[T]): ...
        """,
        """
        from app.application.ports.order_service_interface import OrderService
        class DefaultOrderService(OrderService): ...
        """,
        """
        from typing import Protocol
        class Local(Protocol): ...
        """,
        """
        from abc import ABC
        class Base(ABC): ...
        """,
        """
        import abc
        class Base(metaclass=abc.ABCMeta): ...
        """,
    ],
)
def test_valid(project: Project, source: str) -> None:
    project.write("src/app/application/interfaces/__init__.py")
    project.write("src/app/application/interfaces/order_service_interface.py")
    assert project.codes(SERVICE, source) == []


@pytest.mark.parametrize(
    ("source", "expected"),
    [
        ("class DefaultOrderService: ...", "must subclass a port"),
        ("class DefaultOrderService(object): ...", "must subclass a port"),
        (
            "from typing import Protocol\n"
            "class Port(Protocol): ...\n"
            "class DefaultOrderService(Port): ...",
            "subclasses Port, but none of them is a port",
        ),
        (
            "from app.application.policies.x_policy import Base\n"
            "class DefaultOrderService(Base): ...",
            "subclasses Base",
        ),
        ("from somewhere import Base\nclass DefaultOrderService(Base): ...", "subclasses Base"),
        ("class DefaultOrderService(make_base()): ...", "subclasses make_base()"),
    ],
)
def test_invalid(project: Project, source: str, expected: str) -> None:
    problems = project.problems(SERVICE, source)
    assert [p.code for p in problems] == ["DDD005"]
    assert expected in problems[0].message


def test_only_port_kinds_are_checked(project: Project) -> None:
    assert project.codes("src/app/application/policies/size_policy.py", "class X: ...") == []
    assert project.codes("src/app/presentation/controllers/x_controller.py", "class X: ...") == []
    for path in [
        "src/app/infrastructure/db/sql_repository.py",
        "src/app/infrastructure/db/sql_adapter.py",
        "src/app/infrastructure/http/stripe_gateway.py",
    ]:
        assert project.codes(path, "class X: ...") == ["DDD005"]


def test_options(project: Project) -> None:
    project.configure(
        """
        [tool.ddd.rules.service-implements-port]
        kinds = ["policy"]
        port_folders = ["ports"]
        port_kinds = ["port"]

        [tool.ddd.layers.domain]
        extra_kinds = ["port"]
        """
    )
    assert project.codes(SERVICE, "class X: ...") == []
    source = "from app.domain.ports.clock import Clock\nclass X(Clock): ..."
    assert project.codes("src/app/application/policies/x_policy.py", source) == []
    source = "from app.domain.model.clock_port import Clock\nclass X(Clock): ..."
    assert project.codes("src/app/application/policies/x_policy.py", source) == []
