from __future__ import annotations

import ast
import textwrap
from collections.abc import Iterator
from pathlib import Path

import pytest

from flake8_ddd import imports, settings
from flake8_ddd.checker import check_tree
from flake8_ddd.rule import Problem


class Project:
    """A throwaway project: `pyproject.toml`, `src/app/` and whatever files a test writes."""

    def __init__(self, root: Path) -> None:
        self.root = root
        self.configure("")
        self.write("src/app/__init__.py")

    def configure(self, toml: str) -> None:
        text = "[tool.ddd]\n" + textwrap.dedent(toml)
        (self.root / "pyproject.toml").write_text(text, encoding="utf-8")
        self._clear()

    def write(self, relative: str, source: str = "") -> Path:
        path = self.root / relative
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(textwrap.dedent(source), encoding="utf-8")
        self._clear()
        return path

    def problems(self, relative: str, source: str | None = None) -> list[Problem]:
        path = self.root / relative
        if source is not None or not path.exists():
            self.write(relative, source or "")
        tree = ast.parse(path.read_text(encoding="utf-8"))
        return check_tree(path, tree)

    def codes(self, relative: str, source: str | None = None) -> list[str]:
        return [problem.code for problem in self.problems(relative, source)]

    def lines(self, relative: str, source: str | None = None, code: str = "") -> list[int]:
        return [p.line for p in self.problems(relative, source) if p.code.startswith(code)]

    @staticmethod
    def _clear() -> None:
        settings.clear_caches()
        imports.clear_caches()


@pytest.fixture
def project(tmp_path: Path) -> Iterator[Project]:
    yield Project(tmp_path)
    Project._clear()
