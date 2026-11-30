"""Shared knowledge about ports: which files hold them and which classes are abstract."""

from __future__ import annotations

import ast
from collections.abc import Iterable

from ..layers import FileInfo
from ..settings import normalize

ABSTRACT_BASES = frozenset({"Protocol", "ABC"})
ABSTRACT_METACLASSES = frozenset({"ABCMeta"})


def is_port_file(info: FileInfo, port_folders: Iterable[str], port_kinds: Iterable[str]) -> bool:
    folders = {normalize(folder) for folder in port_folders}
    kinds = {normalize(kind) for kind in port_kinds}
    return any(normalize(folder) in folders for folder in info.folders) or (
        info.normalized_kind is not None and info.normalized_kind in kinds
    )


def base_name(expression: ast.expr) -> str | None:
    """The dotted name of a base class: `Port` in `Port[T]`, `ports.Port` in `ports.Port`."""
    if isinstance(expression, ast.Subscript):
        expression = expression.value
    parts: list[str] = []
    while isinstance(expression, ast.Attribute):
        parts.append(expression.attr)
        expression = expression.value
    if not isinstance(expression, ast.Name):
        return None
    parts.append(expression.id)
    return ".".join(reversed(parts))


def last_name(expression: ast.expr) -> str | None:
    name = base_name(expression)
    return None if name is None else name.rsplit(".", 1)[-1]


def is_abstract(node: ast.ClassDef) -> bool:
    """A Protocol or ABC: a port itself, not an implementation."""
    if any(last_name(base) in ABSTRACT_BASES for base in node.bases):
        return True
    return any(
        keyword.arg == "metaclass" and last_name(keyword.value) in ABSTRACT_METACLASSES
        for keyword in node.keywords
    )
