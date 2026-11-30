"""Import collection and resolution to first-party files.

Imports are resolved by module name, without importing the user's code. Relative imports resolve
against the importing file; absolute imports resolve under a source root when their top-level
name is a first-party package. Everything else is a third-party package or the standard library.
"""

from __future__ import annotations

import ast
from dataclasses import dataclass
from functools import cache
from pathlib import Path

from .settings import Settings


@cache
def _is_file(path: Path) -> bool:
    return path.is_file()


@cache
def _is_dir(path: Path) -> bool:
    return path.is_dir()


def clear_caches() -> None:
    _is_file.cache_clear()
    _is_dir.cache_clear()


STATEMENT_BODIES = ("body", "orelse", "finalbody", "handlers", "cases")
"""Fields that hold nested statements (`handlers` and `cases` hold nodes with a `body`)."""


@dataclass(frozen=True)
class ImportRef:
    """One imported module, with the statement that imports it."""

    node: ast.Import | ast.ImportFrom
    module: str
    """The module as written, with leading dots for relative imports (`..domain.model`)."""
    path: Path | None
    """The first-party file the import resolves to; None for packages and the standard library."""
    type_checking: bool
    """The import is inside `if TYPE_CHECKING:`."""
    local_names: tuple[str, ...]
    """Names the import binds in the importing module."""

    @property
    def internal(self) -> bool:
        return self.path is not None


def is_type_checking_test(test: ast.expr) -> bool:
    if isinstance(test, ast.Name):
        return test.id == "TYPE_CHECKING"
    return isinstance(test, ast.Attribute) and test.attr == "TYPE_CHECKING"


def _module_path(base: Path, parts: list[str], *, must_exist: bool) -> Path | None:
    """`base/a/b.py`, or `base/a/b/__init__.py` when `b` is a package (or namespace package)."""
    candidate = base.joinpath(*parts)
    for suffix in (".py", ".pyi"):
        file = candidate.with_name(candidate.name + suffix) if parts else None
        if file is not None and _is_file(file):
            return file
    if _is_dir(candidate):
        return candidate / "__init__.py"
    if must_exist:
        return None
    return candidate / "__init__.py" if not parts else candidate.with_name(candidate.name + ".py")


class _Resolver:
    def __init__(self, file: Path, settings: Settings) -> None:
        self.file = file
        self.settings = settings

    def _base(self, level: int, top: str | None) -> Path | None:
        """The directory a module path starts from: the importing package, or a source root."""
        if level:
            base = self.file.parent
            for _ in range(level - 1):
                base = base.parent
            return base
        if top is None or top not in self.settings.first_party:
            return None
        roots = self.settings.source_roots
        return next(
            (root for root in roots if _is_dir(root / top) or _is_file(root / f"{top}.py")),
            roots[0],
        )

    def resolve(self, level: int, parts: list[str], *, must_exist: bool = False) -> Path | None:
        base = self._base(level, parts[0] if parts else None)
        return None if base is None else _module_path(base, parts, must_exist=must_exist)

    def absolute(self, parts: list[str]) -> Path | None:
        return self.resolve(0, parts)


def collect_imports(tree: ast.Module, file: Path, settings: Settings) -> list[ImportRef]:
    """Every import in the module, including those inside functions and `if TYPE_CHECKING:`."""
    resolver = _Resolver(file, settings)
    refs: list[ImportRef] = []

    def visit(node: ast.AST, type_checking: bool) -> None:
        # Imports are statements: walk statement bodies only, never into expressions.
        if isinstance(node, ast.Import):
            for alias in node.names:
                parts = alias.name.split(".")
                # `import a.b` binds `a`, but code names the module `a.b`: keep the dotted name.
                local = alias.asname or alias.name
                refs.append(
                    ImportRef(
                        node=node,
                        module=alias.name,
                        path=resolver.absolute(parts),
                        type_checking=type_checking,
                        local_names=(local,),
                    )
                )
            return
        if isinstance(node, ast.ImportFrom):
            refs.extend(_from_import(node, resolver, type_checking))
            return
        if isinstance(node, ast.If) and is_type_checking_test(node.test):
            for child in node.body:
                visit(child, True)
            for child in node.orelse:
                visit(child, type_checking)
            return
        for name in STATEMENT_BODIES:
            for nested in getattr(node, name, ()):
                visit(nested, type_checking)

    visit(tree, False)
    return refs


def _from_import(node: ast.ImportFrom, resolver: _Resolver, type_checking: bool) -> list[ImportRef]:
    parts = node.module.split(".") if node.module else []
    written = "." * node.level + (node.module or "")
    if node.level == 0 and parts and parts[0] not in resolver.settings.first_party:
        return [ImportRef(node, written, None, type_checking, tuple(_locals(node)))]

    # `from package import submodule` imports a module, not a name: resolve each alias on its own.
    by_path: dict[Path | None, tuple[str, list[str]]] = {}
    for alias in node.names:
        star = alias.name == "*"
        submodule = (
            None if star else resolver.resolve(node.level, [*parts, alias.name], must_exist=True)
        )
        if submodule is not None:
            module = written + ("" if written.endswith(".") else ".") + alias.name
            path: Path | None = submodule
        else:
            module = written
            path = resolver.resolve(node.level, parts)
        entry = by_path.setdefault(path, (module, []))
        if not star:
            entry[1].append(alias.asname or alias.name)
    return [
        ImportRef(node, module, path, type_checking, tuple(names))
        for path, (module, names) in by_path.items()
    ]


def _locals(node: ast.ImportFrom) -> list[str]:
    return [alias.asname or alias.name for alias in node.names if alias.name != "*"]
