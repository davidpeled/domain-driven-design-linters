"""DDD001 file-in-correct-layer: each file kind lives in the layer that owns it."""

from __future__ import annotations

from collections.abc import Iterator, Mapping
from typing import Any

from ..rule import Context, Problem, Rule, at

CODE = "DDD001"


def check(context: Context, _options: Mapping[str, Any]) -> Iterator[Problem]:
    info = context.info
    if info is None or info.normalized_kind is None:
        return
    owners = context.settings.kind_owners.get(info.normalized_kind, ())
    if not owners or info.layer in owners:
        return
    expected = " or ".join(f"{layer.folder}/" for layer in owners)
    yield at(
        None,
        CODE,
        f"{info.file_name} is a {info.kind} and belongs in {expected}, not {info.layer.folder}/. "
        "Move it, or change [tool.ddd.layers] if this kind belongs here.",
    )


RULE = Rule(
    code=CODE,
    name="file-in-correct-layer",
    description=(
        "Require each file kind (the `kind` in `name_kind.py`) to live in the layer that owns it"
    ),
    defaults={},
    check=check,
)
