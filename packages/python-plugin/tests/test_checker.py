from __future__ import annotations

import ast
from pathlib import Path

import pytest

from flake8_ddd.checker import check_tree, selected
from flake8_ddd.plugin import DddChecker
from tests.conftest import Project


@pytest.mark.parametrize(
    ("code", "select", "ignore", "expected"),
    [
        ("DDD003", [], [], True),
        ("DDD003", ["DDD"], [], True),
        ("DDD003", ["DDD004"], [], False),
        ("DDD003", [], ["DDD003"], False),
        ("DDD003", ["DDD003"], ["DDD"], True),
        ("DDD003", ["DDD"], ["DDD00"], False),
    ],
)
def test_selected(code: str, select: list[str], ignore: list[str], expected: bool) -> None:
    assert selected(code, select, ignore) is expected


def test_check_tree_selection(project: Project) -> None:
    path = project.write("src/app/application/order_controller.py", "import os")
    tree = ast.parse("")
    assert [p.code for p in check_tree(path, tree)] == ["DDD001"]
    assert check_tree(path, tree, ignore=["DDD001"]) == []
    assert check_tree(path, tree, select=["DDD002"]) == []


def test_files_outside_layers_are_skipped(project: Project) -> None:
    path = project.write("src/app/main.py", "import os")
    assert check_tree(path, ast.parse("import os")) == []


def test_flake8_checker(project: Project) -> None:
    path = project.write("src/app/application/order_controller.py")
    results = list(DddChecker(ast.parse(""), str(path)).run())
    assert len(results) == 1
    line, col, text, kind = results[0]
    assert (line, col, kind) == (1, 0, DddChecker)
    assert text.startswith("DDD001 ")
    assert list(DddChecker(ast.parse(""), "stdin").run()) == []


def test_flake8_end_to_end(project: Project, monkeypatch: pytest.MonkeyPatch) -> None:
    from flake8.main.cli import main as flake8_main

    project.write("src/app/application/order_controller.py", "import os  # noqa: F401\n")
    project.write("src/app/domain/model/order_entity.py", "import os  # noqa: DDD004\n")
    monkeypatch.chdir(project.root)
    assert flake8_main(["--select", "DDD", "src"]) == 1
    project.write("src/app/application/order_controller.py", "# noqa: DDD001\n")
    assert flake8_main(["--select", "DDD", "src"]) == 0


def test_path_is_resolved(project: Project, monkeypatch: pytest.MonkeyPatch) -> None:
    project.write("src/app/application/order_controller.py")
    monkeypatch.chdir(project.root)
    relative = Path("src/app/application/order_controller.py")
    assert [p.code for p in check_tree(relative, ast.parse(""))] == ["DDD001"]
