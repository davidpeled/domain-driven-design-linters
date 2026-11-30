"""Project settings: the default layer layout and `[tool.ddd]` in `pyproject.toml`.

Every default here can be overridden from `[tool.ddd]`. This module is the counterpart of
`layers.ts` and `settings.ts` in the ESLint plugin.
"""

from __future__ import annotations

import tomllib
from collections.abc import Mapping, Sequence
from dataclasses import dataclass, field
from functools import cache
from pathlib import Path
from typing import Any

ANY = "any"

DEFAULT_LAYERS: Mapping[str, tuple[tuple[str, ...], tuple[str, ...] | None]] = {
    "domain": (
        (
            "contract",
            "interface",
            "error",
            "entity",
            "value_object",
            "aggregate",
            "event",
            "constants",
        ),
        ("contracts", "interfaces", "errors", "model", "events", "constants"),
    ),
    "application": (
        ("service", "use_case", "policy", "strategy", "mapper", "job", "interface", "constants"),
        ("services", "interfaces", "policies", "strategies", "mappers", "jobs", "use_cases"),
    ),
    "infrastructure": (
        (
            "repository",
            "adapter",
            "gateway",
            "factory",
            "resolver",
            "migrator",
            "health_check",
            "config",
            "strategy",
            "mapper",
            "client",
            "constants",
        ),
        None,
    ),
    "presentation": (
        ("controller", "router", "middleware", "schema", "builder", "mapper", "view", "constants"),
        ("controllers", "endpoints", "middlewares", "schemas", "mappers", "views"),
    ),
}
"""Layer name -> (file kinds, allowed sub-folders or None for any)."""

DEFAULT_SOURCE_ROOT = "src"
SETTINGS_KEYS = frozenset(
    {"source_roots", "first_party", "include_stubs", "layers", "rules", "select", "ignore"}
)
LAYER_KEYS = frozenset({"folder", "kinds", "extra_kinds", "subfolders", "extra_subfolders"})


class ConfigError(ValueError):
    """`[tool.ddd]` holds a value the plugin cannot use."""


def normalize(value: str) -> str:
    """Lower-case and drop `-` / `_`, so `use_case`, `useCase` and `use-case` compare equal."""
    return value.lower().replace("-", "").replace("_", "")


@dataclass(eq=False, frozen=True)
class Layer:
    name: str
    folder: str
    kinds: Mapping[str, str]
    """Normalized kind -> kind as written."""
    subfolders: Mapping[str, str] | None
    """Normalized sub-folder -> name as written, or None when any sub-folder is allowed."""


@dataclass(eq=False, frozen=True)
class Settings:
    project_root: Path
    source_roots: tuple[Path, ...]
    first_party: frozenset[str]
    include_stubs: bool
    layers: tuple[Layer, ...]
    kind_owners: Mapping[str, tuple[Layer, ...]]
    """Normalized kind -> the layers it belongs to."""
    rules: Mapping[str, Mapping[str, Any]]
    select: tuple[str, ...]
    ignore: tuple[str, ...]
    file_cache: dict[Path, Any] = field(default_factory=dict)
    """Path -> classification, so the rules share one classification per file."""

    def layer_by_folder(self, folder: str) -> Layer | None:
        return next((layer for layer in self.layers if layer.folder == folder), None)


def _str_list(value: object, key: str) -> list[str]:
    if not isinstance(value, list) or not all(isinstance(item, str) for item in value):
        raise ConfigError(f"[tool.ddd] {key} must be a list of strings.")
    return list(value)


def _bool(value: object, key: str) -> bool:
    if not isinstance(value, bool):
        raise ConfigError(f"[tool.ddd] {key} must be true or false.")
    return value


def _table(value: object, key: str) -> Mapping[str, Any]:
    if not isinstance(value, Mapping):
        raise ConfigError(f"[tool.ddd] {key} must be a table.")
    return value


def _check_keys(table: Mapping[str, Any], allowed: frozenset[str], key: str) -> None:
    unknown = sorted(set(table) - allowed)
    if unknown:
        raise ConfigError(
            f"[tool.ddd{key}] has unknown key(s): {', '.join(unknown)}. "
            f"Allowed: {', '.join(sorted(allowed))}."
        )


def _resolve_layer(name: str, override: Mapping[str, Any]) -> Layer:
    _check_keys(override, LAYER_KEYS, f".layers.{name}")
    default_kinds, default_subfolders = DEFAULT_LAYERS.get(name, ((), None))
    key = f"layers.{name}"

    kinds = (
        _str_list(override["kinds"], f"{key}.kinds") if "kinds" in override else list(default_kinds)
    )
    kinds += _str_list(override.get("extra_kinds", []), f"{key}.extra_kinds")

    subfolders: list[str] | None
    if "subfolders" in override:
        raw = override["subfolders"]
        subfolders = None if raw == ANY else _str_list(raw, f"{key}.subfolders")
    elif name in DEFAULT_LAYERS:
        subfolders = None if default_subfolders is None else list(default_subfolders)
    else:
        subfolders = None
    extra = _str_list(override.get("extra_subfolders", []), f"{key}.extra_subfolders")
    if subfolders is not None:
        subfolders += extra

    folder = override.get("folder", name)
    if not isinstance(folder, str) or not folder:
        raise ConfigError(f"[tool.ddd] {key}.folder must be a non-empty string.")
    return Layer(
        name=name,
        folder=folder,
        kinds={normalize(kind): kind for kind in kinds},
        subfolders=None if subfolders is None else {normalize(s): s for s in subfolders},
    )


def _detect_first_party(source_roots: Sequence[Path]) -> set[str]:
    names: set[str] = set()
    for root in source_roots:
        if not root.is_dir():
            continue
        for child in root.iterdir():
            if child.name.startswith("."):
                continue
            if child.is_dir() and (child / "__init__.py").is_file():
                names.add(child.name)
            elif child.suffix == ".py" and child.is_file():
                names.add(child.stem)
    return names


def build_settings(raw: Mapping[str, Any], project_root: Path) -> Settings:
    """Resolve a `[tool.ddd]` table (possibly empty) against the defaults."""
    _check_keys(raw, SETTINGS_KEYS, "")
    project_root = project_root.resolve()

    if "source_roots" in raw:
        roots = [
            (project_root / root).resolve()
            for root in _str_list(raw["source_roots"], "source_roots")
        ]
    elif (project_root / DEFAULT_SOURCE_ROOT).is_dir():
        roots = [project_root / DEFAULT_SOURCE_ROOT]
    else:
        roots = [project_root]

    overrides = _table(raw.get("layers", {}), "layers")
    names = list(dict.fromkeys([*DEFAULT_LAYERS, *overrides]))
    layers: list[Layer] = []
    for name in names:
        override = overrides.get(name, {})
        if override is False:
            continue
        layers.append(_resolve_layer(name, _table(override, f"layers.{name}")))

    kind_owners: dict[str, tuple[Layer, ...]] = {}
    for layer in layers:
        for kind in layer.kinds:
            kind_owners[kind] = (*kind_owners.get(kind, ()), layer)

    rules = _table(raw.get("rules", {}), "rules")
    for rule_name, options in rules.items():
        _table(options, f"rules.{rule_name}")

    first_party = _detect_first_party(roots) | set(
        _str_list(raw.get("first_party", []), "first_party")
    )
    return Settings(
        project_root=project_root,
        source_roots=tuple(roots),
        first_party=frozenset(first_party),
        include_stubs=_bool(raw.get("include_stubs", False), "include_stubs"),
        layers=tuple(layers),
        kind_owners=kind_owners,
        rules=rules,
        select=tuple(_str_list(raw.get("select", []), "select")),
        ignore=tuple(_str_list(raw.get("ignore", []), "ignore")),
    )


@cache
def _find_pyproject(directory: Path) -> Path | None:
    for candidate in (directory, *directory.parents):
        pyproject = candidate / "pyproject.toml"
        if pyproject.is_file():
            return pyproject
    return None


@cache
def _load(pyproject: Path | None, fallback_root: Path) -> Settings:
    if pyproject is None:
        return build_settings({}, fallback_root)
    with pyproject.open("rb") as handle:
        try:
            data = tomllib.load(handle)
        except tomllib.TOMLDecodeError as error:
            raise ConfigError(f"{pyproject} is not valid TOML: {error}") from error
    raw = data.get("tool", {}).get("ddd", {})
    return build_settings(_table(raw, ""), pyproject.parent)


@cache
def _resolve_dir(directory: Path) -> Path:
    return directory.resolve()


def resolve_path(path: Path) -> Path:
    """`path.resolve()` with the directory part cached: resolving is the costliest step."""
    return _resolve_dir(path.parent) / path.name


def settings_for(path: Path) -> Settings:
    """Settings from the nearest `pyproject.toml` above `path`, loaded once per project."""
    pyproject = _find_pyproject(resolve_path(path).parent)
    return _load(pyproject, Path.cwd().resolve() if pyproject is None else pyproject.parent)


def clear_caches() -> None:
    """Forget loaded settings (for tests and long-running editors)."""
    _find_pyproject.cache_clear()
    _load.cache_clear()
    _resolve_dir.cache_clear()
