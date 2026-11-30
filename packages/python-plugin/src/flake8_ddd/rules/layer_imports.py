"""DDD003 layer-imports: dependencies point inward, toward the domain."""

from __future__ import annotations

from collections.abc import Iterator, Mapping, Sequence
from typing import Any

from ..layers import FileInfo
from ..rule import Context, Problem, Rule, at
from ..settings import ConfigError, normalize

CODE = "DDD003"

DEFAULT_LAYER_IMPORTS: Mapping[str, list[str]] = {
    "domain": ["domain"],
    "application": ["application", "domain"],
    "infrastructure": ["infrastructure", "domain", "application/interfaces"],
    "presentation": ["presentation", "application", "domain"],
}
"""Layer name -> layers (or `layer/folder`) it may import. Missing layers are not checked."""


def is_allowed(target: FileInfo, entries: Sequence[str]) -> bool:
    for entry in entries:
        layer, *folders = entry.split("/")
        if layer != target.layer.name:
            continue
        if all(
            index < len(target.folders) and normalize(target.folders[index]) == normalize(folder)
            for index, folder in enumerate(folders)
        ):
            return True
    return False


def check(context: Context, options: Mapping[str, Any]) -> Iterator[Problem]:
    info = context.info
    if info is None:
        return
    allow: dict[str, Any] = {**DEFAULT_LAYER_IMPORTS, **options["allow"]}
    entries = allow.get(info.layer.name)
    if entries is None:
        return
    if not isinstance(entries, list) or not all(isinstance(entry, str) for entry in entries):
        raise ConfigError(
            f"[tool.ddd.rules.layer-imports] allow.{info.layer.name} must be a list of strings."
        )

    for ref in context.imports:
        if ref.type_checking and options["ignore_type_checking_imports"]:
            continue
        target = context.classify(ref.path)
        if target is None or is_allowed(target, entries):
            continue
        to = "/".join([target.layer.folder, *target.folders[:1]])
        yield at(
            ref.node,
            CODE,
            f"{info.layer.folder}/ must not import from {to}/ ({ref.module}). "
            f"{info.layer.folder}/ may import: {', '.join(entries)}. "
            "Dependencies point inward; depend on a port instead.",
        )


RULE = Rule(
    code=CODE,
    name="layer-imports",
    description="Enforce the dependency direction between layers: dependencies point inward",
    defaults={"allow": {}, "ignore_type_checking_imports": False},
    check=check,
)
