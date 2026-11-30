"""What every rule shares: the rule record, the per-file context and the problem it reports."""

from __future__ import annotations

import ast
from collections.abc import Callable, Iterator, Mapping
from dataclasses import dataclass, field
from pathlib import Path
from typing import Any, NamedTuple

from .imports import ImportRef, collect_imports
from .layers import FileInfo, classify
from .settings import ConfigError, Settings


class Problem(NamedTuple):
    line: int
    col: int
    code: str
    message: str

    def text(self) -> str:
        return f"{self.code} {self.message}"


@dataclass
class Context:
    """One file being checked. Classification and imports are computed once, shared by all rules."""

    path: Path
    tree: ast.Module
    settings: Settings
    _imports: list[ImportRef] | None = field(default=None, repr=False)

    @property
    def info(self) -> FileInfo | None:
        return classify(self.path, self.settings)

    @property
    def imports(self) -> list[ImportRef]:
        if self._imports is None:
            self._imports = collect_imports(self.tree, self.path, self.settings)
        return self._imports

    def classify(self, path: Path | None) -> FileInfo | None:
        return None if path is None else classify(path, self.settings)


Check = Callable[[Context, Mapping[str, Any]], Iterator[Problem]]


@dataclass(frozen=True)
class Rule:
    code: str
    name: str
    description: str
    defaults: Mapping[str, Any]
    check: Check

    def options(self, settings: Settings) -> dict[str, Any]:
        """The rule's defaults, overridden by `[tool.ddd.rules.<name>]`."""
        given = settings.rules.get(self.name, {})
        unknown = sorted(set(given) - set(self.defaults))
        if unknown:
            allowed = ", ".join(sorted(self.defaults)) or "none"
            raise ConfigError(
                f"[tool.ddd.rules.{self.name}] has unknown option(s): {', '.join(unknown)}. "
                f"Allowed: {allowed}."
            )
        for key, value in given.items():
            expected = type(self.defaults[key])
            if not isinstance(value, expected) or (
                expected is list and not all(isinstance(item, str) for item in value)
            ):
                raise ConfigError(
                    f"[tool.ddd.rules.{self.name}] {key} must be a {_type_name(expected)}."
                )
        return {**self.defaults, **given}

    def run(self, context: Context) -> Iterator[Problem]:
        return self.check(context, self.options(context.settings))


def _type_name(kind: type) -> str:
    return {list: "list of strings", dict: "table", bool: "boolean"}.get(kind, kind.__name__)


def at(node: ast.stmt | ast.expr | None, code: str, message: str) -> Problem:
    """A problem at a node, or at the top of the file for path-only problems."""
    if node is None:
        return Problem(1, 0, code, message)
    return Problem(node.lineno, node.col_offset, code, message)
