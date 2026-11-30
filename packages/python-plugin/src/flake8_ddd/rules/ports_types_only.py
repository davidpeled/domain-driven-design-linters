"""DDD007 ports-types-only: port modules (interfaces/ and `*_interface.py`) hold types only."""

from __future__ import annotations

import ast
from collections.abc import Iterator, Mapping
from typing import Any

from ..imports import is_type_checking_test
from ..rule import Context, Problem, Rule, at
from ._ports import is_abstract, is_port_file, last_name

CODE = "DDD007"
MESSAGE = (
    "Ports hold types only. Move this runtime code out of the port module: an implementation "
    "belongs in an adapter, a value in a contract or constants module."
)

TYPE_FACTORIES = frozenset({"TypeVar", "ParamSpec", "TypeVarTuple", "NewType"})
TYPE_ALIAS_ANNOTATIONS = frozenset({"TypeAlias"})
TYPE_GUARDS = frozenset({"TypeGuard", "TypeIs"})
SHAPE_BASES = frozenset({"TypedDict", "NamedTuple"})
SHAPE_DECORATORS = frozenset({"dataclass"})


def _is_docstring_or_ellipsis(node: ast.stmt) -> bool:
    return isinstance(node, ast.Pass) or (
        isinstance(node, ast.Expr)
        and isinstance(node.value, ast.Constant)
        and (isinstance(node.value.value, str) or node.value.value is Ellipsis)
    )


def _is_not_implemented(node: ast.stmt) -> bool:
    if not isinstance(node, ast.Raise) or node.exc is None:
        return False
    exc = node.exc.func if isinstance(node.exc, ast.Call) else node.exc
    return isinstance(exc, ast.Name) and exc.id == "NotImplementedError"


def _is_stub(function: ast.FunctionDef | ast.AsyncFunctionDef) -> bool:
    return all(
        _is_docstring_or_ellipsis(node) or _is_not_implemented(node) for node in function.body
    )


def _is_type_guard(node: ast.stmt) -> bool:
    return (
        isinstance(node, ast.FunctionDef | ast.AsyncFunctionDef)
        and node.returns is not None
        and last_name(node.returns) in TYPE_GUARDS
    )


def _is_dunder_all(node: ast.stmt) -> bool:
    targets = (
        node.targets
        if isinstance(node, ast.Assign)
        else [node.target]
        if isinstance(node, ast.AnnAssign)
        else []
    )
    return any(isinstance(target, ast.Name) and target.id == "__all__" for target in targets)


def _is_type_declaration(node: ast.stmt) -> bool:
    type_alias = getattr(ast, "TypeAlias", None)  # `type X = ...`, Python 3.12+
    if type_alias is not None and isinstance(node, type_alias):
        return True
    if isinstance(node, ast.AnnAssign):
        return node.value is None or last_name(node.annotation) in TYPE_ALIAS_ANNOTATIONS
    if isinstance(node, ast.Assign) and isinstance(node.value, ast.Call):
        return last_name(node.value.func) in TYPE_FACTORIES
    return False


def _is_shape(node: ast.ClassDef) -> bool:
    decorators = (
        decorator.func if isinstance(decorator, ast.Call) else decorator
        for decorator in node.decorator_list
    )
    return any(last_name(base) in SHAPE_BASES for base in node.bases) or any(
        last_name(decorator) in SHAPE_DECORATORS for decorator in decorators
    )


def _class_problems(node: ast.ClassDef) -> Iterator[ast.stmt]:
    """Statements in a class body that are not allowed in a port module."""
    if is_abstract(node):
        for member in node.body:
            if _is_docstring_or_ellipsis(member) or (
                isinstance(member, ast.AnnAssign) and member.value is None
            ):
                continue
            if isinstance(member, ast.FunctionDef | ast.AsyncFunctionDef) and _is_stub(member):
                continue
            yield member
    elif _is_shape(node):
        for member in node.body:
            if not (_is_docstring_or_ellipsis(member) or isinstance(member, ast.AnnAssign)):
                yield member
    else:
        yield node


def _problems(body: list[ast.stmt], allow_type_guards: bool) -> Iterator[ast.stmt]:
    for node in body:
        if isinstance(node, ast.Import | ast.ImportFrom):
            continue
        if _is_docstring_or_ellipsis(node) or _is_dunder_all(node) or _is_type_declaration(node):
            continue
        if isinstance(node, ast.If) and is_type_checking_test(node.test):
            yield from _problems([*node.body, *node.orelse], allow_type_guards)
            continue
        if isinstance(node, ast.ClassDef):
            yield from _class_problems(node)
            continue
        if allow_type_guards and _is_type_guard(node):
            continue
        yield node


def check(context: Context, options: Mapping[str, Any]) -> Iterator[Problem]:
    info = context.info
    if info is None or not is_port_file(info, options["port_folders"], options["port_kinds"]):
        return
    for node in _problems(context.tree.body, options["allow_type_guards"]):
        yield at(node, CODE, MESSAGE)


RULE = Rule(
    code=CODE,
    name="ports-types-only",
    description=(
        "Require port modules (`interfaces/` folders and `*_interface.py`) to hold types only"
    ),
    defaults={
        "allow_type_guards": True,
        "port_folders": ["interfaces"],
        "port_kinds": ["interface"],
    },
    check=check,
)
