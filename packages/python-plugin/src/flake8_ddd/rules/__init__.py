"""The rule registry. Codes never change meaning and are never reused."""

from __future__ import annotations

from ..rule import Rule
from . import (
    allowed_layer_subfolders,
    depend_on_ports,
    file_in_correct_layer,
    layer_imports,
    no_framework_in_domain,
    no_layer_barrels,
    ports_types_only,
    service_implements_port,
)

RULES: tuple[Rule, ...] = (
    file_in_correct_layer.RULE,
    allowed_layer_subfolders.RULE,
    layer_imports.RULE,
    no_framework_in_domain.RULE,
    service_implements_port.RULE,
    depend_on_ports.RULE,
    ports_types_only.RULE,
    no_layer_barrels.RULE,
)

CONFIG_ERROR_CODE = "DDD000"
"""Reported at the top of a file when `[tool.ddd]` cannot be used."""

__all__ = ["CONFIG_ERROR_CODE", "RULES"]
