"""DDD002 allowed-layer-subfolders: only the configured sub-folders directly inside a layer."""

from __future__ import annotations

from collections.abc import Iterator, Mapping
from typing import Any

from ..rule import Context, Problem, Rule, at
from ..settings import normalize

CODE = "DDD002"


def check(context: Context, _options: Mapping[str, Any]) -> Iterator[Problem]:
    info = context.info
    if info is None or not info.folders or info.layer.subfolders is None:
        return
    folder = info.folders[0]
    if normalize(folder) in info.layer.subfolders:
        return
    allowed = ", ".join(info.layer.subfolders.values()) or "none"
    layer = info.layer.folder
    yield at(
        None,
        CODE,
        f"{layer}/{folder}/ is not an allowed folder in {layer}/. Allowed: {allowed}.",
    )


RULE = Rule(
    code=CODE,
    name="allowed-layer-subfolders",
    description="Allow only the configured sub-folders directly inside each layer",
    defaults={},
    check=check,
)
