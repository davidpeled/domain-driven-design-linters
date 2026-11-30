"""DDD004 no-framework-in-domain: the domain imports only an allow-list of packages."""

from __future__ import annotations

import sys
from collections.abc import Iterator, Mapping, Sequence
from typing import Any

from ..rule import Context, Problem, Rule, at

CODE = "DDD004"

DEFAULT_STDLIB = [
    "__future__",
    "abc",
    "collections.abc",
    "dataclasses",
    "datetime",
    "decimal",
    "enum",
    "fractions",
    "functools",
    "itertools",
    "math",
    "operator",
    "re",
    "typing",
    "uuid",
]
"""Pure, side-effect-free standard modules a Python domain cannot do without."""


def matches(module: str, entries: Sequence[str]) -> bool:
    """`module` is an entry or a submodule of one (`a.b` matches `a`); `a.*` matches `a` too."""
    for entry in entries:
        name = entry.removesuffix(".*")
        if module == name or module.startswith(name + "."):
            return True
    return False


def check(context: Context, options: Mapping[str, Any]) -> Iterator[Problem]:
    info = context.info
    if info is None or info.layer.name not in options["layers"]:
        return
    allowed = [*options["allow"], *options["stdlib"], *options["allow_stdlib"]]
    for ref in context.imports:
        if ref.internal or ref.module.startswith("."):
            continue
        if ref.type_checking and options["allow_type_checking_imports"]:
            continue
        if matches(ref.module, allowed):
            continue
        top = ref.module.split(".", 1)[0]
        what = "standard-library module" if top in sys.stdlib_module_names else "package"
        yield at(
            ref.node,
            CODE,
            f'{info.layer.folder}/ is framework-free: {what} "{ref.module}" is not on its '
            "allow-list. Define a port in domain/interfaces/ and implement it in "
            "infrastructure/, or add it to [tool.ddd.rules.no-framework-in-domain] allow if it "
            "is a pure library.",
        )


RULE = Rule(
    code=CODE,
    name="no-framework-in-domain",
    description="Keep the domain framework-free: no packages or I/O modules except an allow-list",
    defaults={
        "layers": ["domain"],
        "allow": [],
        "stdlib": DEFAULT_STDLIB,
        "allow_stdlib": [],
        "allow_type_checking_imports": False,
    },
    check=check,
)
