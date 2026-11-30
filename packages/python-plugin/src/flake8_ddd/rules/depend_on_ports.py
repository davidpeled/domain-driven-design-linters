"""DDD006 depend-on-ports: application and presentation import ports, not implementations."""

from __future__ import annotations

from collections.abc import Iterator, Mapping
from typing import Any

from ..rule import Context, Problem, Rule, at
from ..settings import normalize
from .service_implements_port import DEFAULT_PORT_KINDS

CODE = "DDD006"


def check(context: Context, options: Mapping[str, Any]) -> Iterator[Problem]:
    info = context.info
    if info is None or info.layer.name not in options["layers"]:
        return
    kinds = {normalize(kind) for kind in options["kinds"]}
    for ref in context.imports:
        target = context.classify(ref.path)
        if target is None or target.normalized_kind not in kinds:
            continue
        yield at(
            ref.node,
            CODE,
            f"Import the port, not the concrete {target.kind} ({ref.module}). Depend on its "
            "Protocol from an interfaces/ module and let the composition root inject the "
            "implementation.",
        )


RULE = Rule(
    code=CODE,
    name="depend-on-ports",
    description=(
        "Require application and presentation code to import ports, not concrete services, "
        "repositories or adapters"
    ),
    defaults={"layers": ["application", "presentation"], "kinds": DEFAULT_PORT_KINDS},
    check=check,
)
