from __future__ import annotations

import ast

from flake8_ddd.imports import collect_imports
from flake8_ddd.layers import classify
from flake8_ddd.settings import settings_for
from tests.conftest import Project


def test_stubs_are_ignored_unless_included(project: Project) -> None:
    stub = project.write("src/app/application/order_controller.pyi")
    assert classify(stub.resolve(), settings_for(stub)) is None
    project.configure("include_stubs = true")
    assert classify(stub.resolve(), settings_for(stub)) is not None


def test_files_outside_source_roots_and_non_python_files(project: Project) -> None:
    settings = settings_for(project.root / "x.py")
    assert classify(project.root / "other" / "domain" / "x_entity.py", settings) is None
    assert classify(project.root / "src" / "app" / "domain" / "notes.txt", settings) is None
    assert classify(project.root / "src" / "app" / "domain" / "conftest.py", settings) is None
    assert classify(project.root / "src" / "app" / "domain" / "x_test.py", settings) is None


def test_innermost_layer_wins(project: Project) -> None:
    path = project.write("src/app/domain/billing/application/services/x_service.py").resolve()
    info = classify(path, settings_for(path))
    assert info is not None
    assert (info.layer.name, info.folders) == ("application", ("services",))


def test_import_resolution(project: Project) -> None:
    project.write("src/app/domain/__init__.py")
    project.write("src/app/domain/model/__init__.py")
    project.write("src/app/domain/model/order_entity.py")
    project.write("src/app/domain/ns/thing.py")  # namespace package
    project.write("src/single.py")
    path = project.write(
        "src/app/application/services/order_service.py",
        """
        import os.path
        import app.domain.model.order_entity as entity
        import single
        from . import sibling
        from .. import interfaces
        from app.domain import model, missing
        from app.domain.ns import thing
        from app.domain.model import *
        from app.nowhere import x
        """,
    ).resolve()
    settings = settings_for(path)
    refs = collect_imports(ast.parse(path.read_text()), path, settings)
    root = project.root.resolve() / "src"
    resolved = {(ref.module, ref.local_names): ref.path for ref in refs}
    assert resolved[("os.path", ("os.path",))] is None
    assert resolved[("app.domain.model.order_entity", ("entity",))] == (
        root / "app/domain/model/order_entity.py"
    )
    assert resolved[("single", ("single",))] == root / "single.py"
    assert resolved[(".", ("sibling",))] == root / "app/application/services/__init__.py"
    assert resolved[("..", ("interfaces",))] == root / "app/application/__init__.py"
    assert resolved[("app.domain.model", ("model",))] == root / "app/domain/model/__init__.py"
    assert resolved[("app.domain", ("missing",))] == root / "app/domain/__init__.py"
    assert resolved[("app.domain.ns.thing", ("thing",))] == root / "app/domain/ns/thing.py"
    assert resolved[("app.domain.model", ())] == root / "app/domain/model/__init__.py"
    assert resolved[("app.nowhere", ("x",))] == root / "app/nowhere.py"


def test_type_checking_flag(project: Project) -> None:
    path = project.write(
        "src/app/domain/model/x_entity.py",
        """
        import typing
        if typing.TYPE_CHECKING:
            import a
        else:
            import b
        """,
    ).resolve()
    refs = collect_imports(ast.parse(path.read_text()), path, settings_for(path))
    assert {ref.module: ref.type_checking for ref in refs} == {
        "typing": False,
        "a": True,
        "b": False,
    }
