"""The core both front ends (flake8 and `ddd-lint`) call: check one parsed file."""

from __future__ import annotations

import ast
from collections.abc import Iterable
from pathlib import Path

from .rule import Context, Problem
from .rules import CONFIG_ERROR_CODE, RULES
from .settings import ConfigError, Settings, resolve_path, settings_for


def selected(code: str, select: Iterable[str], ignore: Iterable[str]) -> bool:
    """flake8-style selection: the longest matching prefix wins; `ignore` wins a tie."""
    select, ignore = tuple(select), tuple(ignore)
    chosen = max((len(prefix) for prefix in select if code.startswith(prefix)), default=-1)
    ignored = max((len(prefix) for prefix in ignore if code.startswith(prefix)), default=-1)
    if not select:
        chosen = 0
    return chosen >= 0 and chosen > ignored


def check_tree(
    path: Path,
    tree: ast.Module,
    *,
    settings: Settings | None = None,
    select: Iterable[str] = (),
    ignore: Iterable[str] = (),
) -> list[Problem]:
    """Every problem in one file, sorted by position. Config errors become a DDD000 problem."""
    path = resolve_path(path)
    select, ignore = tuple(select), tuple(ignore)
    try:
        settings = settings or settings_for(path)
        context = Context(path=path, tree=tree, settings=settings)
        if context.info is None:
            return []
        problems = [
            problem
            for rule in RULES
            if selected(rule.code, select, ignore)
            for problem in rule.run(context)
        ]
    except ConfigError as error:
        return [Problem(1, 0, CONFIG_ERROR_CODE, str(error))]
    return sorted(problems)
