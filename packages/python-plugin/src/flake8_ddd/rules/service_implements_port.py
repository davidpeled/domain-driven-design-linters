"""DDD005 service-implements-port: implementations subclass a port from an interfaces/ module."""

from __future__ import annotations

import ast
from collections.abc import Iterator, Mapping
from pathlib import Path
from typing import Any

from ..rule import Context, Problem, Rule, at
from ..settings import normalize
from ._ports import base_name, is_abstract, is_port_file

CODE = "DDD005"

DEFAULT_PORT_KINDS = ["service", "repository", "adapter", "gateway", "resolver", "strategy"]
IGNORED_BASES = frozenset({"object", "Generic", "typing.Generic"})


def check(context: Context, options: Mapping[str, Any]) -> Iterator[Problem]:
    info = context.info
    kinds = {normalize(kind) for kind in options["kinds"]}
    if info is None or info.normalized_kind not in kinds:
        return

    # Local name -> the first-party module it comes from.
    sources: dict[str, Path | None] = {}
    for ref in context.imports:
        for name in ref.local_names:
            sources[name] = ref.path

    def is_port(base: ast.expr) -> bool:
        name = base_name(base)
        if name is None:
            return False
        parts = name.split(".")
        # `Port`, or the longest imported prefix of `ports.Port` / `pkg.interfaces.mod.Port`.
        for end in range(len(parts), 0, -1):
            prefix = ".".join(parts[:end])
            if prefix in sources:
                target = context.classify(sources[prefix])
                return target is not None and is_port_file(
                    target, options["port_folders"], options["port_kinds"]
                )
        return False

    for node in context.tree.body:
        if not isinstance(node, ast.ClassDef) or is_abstract(node):
            continue
        bases = [base for base in node.bases if base_name(base) not in IGNORED_BASES]
        if not bases:
            yield at(
                node,
                CODE,
                f"{node.name} must subclass a port (a Protocol or ABC from an interfaces/ module) "
                "so callers and the composition root depend on the abstraction, not on this class.",
            )
        elif not any(is_port(base) for base in bases):
            written = ", ".join(ast.unparse(base) for base in bases)
            yield at(
                node,
                CODE,
                f"{node.name} subclasses {written}, but none of them is a port imported from an "
                "interfaces/ module. Move the port there and import it.",
            )


RULE = Rule(
    code=CODE,
    name="service-implements-port",
    description=(
        "Require service, repository, adapter, gateway, resolver and strategy classes to subclass "
        "a port imported from an interfaces/ module"
    ),
    defaults={
        "kinds": DEFAULT_PORT_KINDS,
        "port_folders": ["interfaces"],
        "port_kinds": ["interface"],
    },
    check=check,
)
