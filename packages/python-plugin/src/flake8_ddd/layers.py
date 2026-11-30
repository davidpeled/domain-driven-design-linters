"""File classification: which layer a file is in, its folders inside the layer and its kind.

Rules never parse paths themselves; they read the `FileInfo` returned here.
"""

from __future__ import annotations

from dataclasses import dataclass
from pathlib import Path

from .settings import Layer, Settings, normalize

CONSTANTS = "constants"
TEST_FOLDERS = frozenset({"tests", "test", "__tests__"})
IGNORED_FILES = frozenset({"conftest.py", "__main__.py"})


@dataclass(frozen=True)
class FileInfo:
    layer: Layer
    folders: tuple[str, ...]
    """Folders between the layer folder and the file."""
    file_name: str
    module_name: str
    """File name without its extension, e.g. `order_controller`."""
    kind: str | None
    """The kind as written in the file name (`health_check` in `db_health_check.py`), if any."""
    normalized_kind: str | None


def _is_test_file(name: str) -> bool:
    stem = name.rsplit(".", 1)[0]
    return stem.startswith("test_") or stem.endswith("_test")


def _source_root_of(path: Path, settings: Settings) -> Path | None:
    best: Path | None = None
    for root in settings.source_roots:
        if path.is_relative_to(root) and (best is None or len(root.parts) > len(best.parts)):
            best = root
    return best


def kind_of(module_name: str, settings: Settings) -> str | None:
    """The longest known kind at the end of the module name, after an underscore."""
    if normalize(module_name) == CONSTANTS:
        return CONSTANTS
    parts = module_name.split("_")
    for start in range(1, len(parts)):
        suffix = parts[start:]
        if suffix[0] and normalize("".join(suffix)) in settings.kind_owners:
            return "_".join(suffix)
    return None


def classify(path: Path, settings: Settings) -> FileInfo | None:
    """Locate a file in the layer layout.

    Returns None for files outside every layer and for tests, which the rules ignore. The path does
    not have to exist, so import targets can be classified without touching the file system.
    """
    if path in settings.file_cache:
        info: FileInfo | None = settings.file_cache[path]
        return info
    info = _classify(path, settings)
    settings.file_cache[path] = info
    return info


def _classify(path: Path, settings: Settings) -> FileInfo | None:
    name = path.name
    if not (name.endswith(".py") or (settings.include_stubs and name.endswith(".pyi"))):
        return None
    if name in IGNORED_FILES or _is_test_file(name):
        return None
    root = _source_root_of(path, settings)
    if root is None:
        return None
    folders = path.parent.relative_to(root).parts
    if any(folder in TEST_FOLDERS for folder in folders):
        return None

    # Prefer the innermost match: nested modules (ordering/billing/domain) get their own layers.
    for index in range(len(folders) - 1, -1, -1):
        layer = settings.layer_by_folder(folders[index])
        if layer is None:
            continue
        module_name = name.rsplit(".", 1)[0]
        kind = None if module_name == "__init__" else kind_of(module_name, settings)
        return FileInfo(
            layer=layer,
            folders=folders[index + 1 :],
            file_name=name,
            module_name=module_name,
            kind=kind,
            normalized_kind=None if kind is None else normalize(kind),
        )
    return None
