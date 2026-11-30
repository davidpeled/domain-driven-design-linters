"""DDD008 no-layer-barrels: `__init__.py` files inside a layer do not import or re-export."""

from __future__ import annotations

import ast
from collections.abc import Iterator, Mapping
from typing import Any

from ..rule import Context, Problem, Rule, at

CODE = "DDD008"


def check(context: Context, _options: Mapping[str, Any]) -> Iterator[Problem]:
    info = context.info
    if info is None or info.file_name != "__init__.py":
        return
    path = "/".join([info.layer.folder, *info.folders, info.file_name])
    for node in ast.walk(context.tree):
        if not isinstance(node, ast.Import | ast.ImportFrom):
            continue
        if isinstance(node, ast.ImportFrom) and node.module == "__future__":
            continue
        yield at(
            node,
            CODE,
            f"Barrel modules hide the layer's structure and cause import cycles. Keep {path} "
            "free of imports and import from the module directly.",
        )


RULE = Rule(
    code=CODE,
    name="no-layer-barrels",
    description="Disallow imports and re-exports in `__init__.py` files inside a layer",
    defaults={},
    check=check,
)
