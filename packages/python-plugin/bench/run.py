"""Rule benchmark: rule time per 1,000 lines on a generated DDD project.

    uv run python bench/run.py [--files 400] [--budget 5] [--out bench-results]

Parsing is done up front and not measured, so the number is the plugin's own cost (classification,
settings, import resolution and the rules). Exits 1 when the median of the runs is above the budget.
"""

from __future__ import annotations

import argparse
import ast
import statistics
import sys
import tempfile
import time
from pathlib import Path

from flake8_ddd import imports, settings
from flake8_ddd.checker import check_tree

LAYOUT = [
    ("domain/model", "entity", "from ordering.domain.errors.domain_error import DomainError"),
    ("domain/interfaces", "interface", "from typing import Protocol"),
    ("application/services", "service", "from ordering.domain.interfaces.x0_interface import X"),
    ("infrastructure/persistence", "repository", "from ordering.domain.model.x0_entity import X"),
    ("presentation/controllers", "controller", "from ordering.application.interfaces import y"),
]

HEADER = '''"""Generated module {index}."""

from __future__ import annotations

{import_line}
from dataclasses import dataclass
'''

BLOCK = """

@dataclass(frozen=True)
class Value{index}x{block}:
    name: str
    amount: int

    def doubled(self) -> int:
        total = 0
        for step in range(self.amount):
            if step % 2:
                total += step * 2
        return total
"""

LINES_PER_FILE = 80
"""The same file length as the ESLint benchmark's generated cases."""


def module_source(index: int, import_line: str) -> str:
    source = HEADER.format(index=index, import_line=import_line)
    block = 0
    while len(source.splitlines()) + len(BLOCK.splitlines()) <= LINES_PER_FILE:
        source += BLOCK.format(index=index, block=block)
        block += 1
    return source + "\n" * (LINES_PER_FILE - len(source.splitlines()))


def generate(root: Path, count: int) -> list[Path]:
    (root / "pyproject.toml").write_text("[tool.ddd]\n", encoding="utf-8")
    package = root / "src" / "ordering"
    package.mkdir(parents=True)
    (package / "__init__.py").touch()
    files = []
    for index in range(count):
        folder, kind, import_line = LAYOUT[index % len(LAYOUT)]
        path = package / folder / f"x{index}_{kind}.py"
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(module_source(index, import_line), encoding="utf-8")
        files.append(path)
    return files


def measure(files: list[Path]) -> tuple[float, int]:
    trees = [(path, ast.parse(path.read_text(encoding="utf-8"))) for path in files]
    lines = sum(len(path.read_text(encoding="utf-8").splitlines()) for path in files)
    settings.clear_caches()
    imports.clear_caches()
    start = time.perf_counter()
    for path, tree in trees:
        check_tree(path, tree)
    return (time.perf_counter() - start) * 1000, lines


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--files", type=int, default=400)
    parser.add_argument("--runs", type=int, default=7)
    parser.add_argument(
        "--budget", type=float, default=None, help="ms of rule time per 1,000 lines"
    )
    parser.add_argument("--out", type=Path, default=None, help="folder for report.md")
    args = parser.parse_args(argv)

    with tempfile.TemporaryDirectory() as directory:
        files = generate(Path(directory), args.files)
        results = [measure(files) for _ in range(args.runs)]
    lines = results[0][1]
    per_kloc = statistics.median(ms for ms, _ in results) / lines * 1000
    per_file = statistics.median(ms for ms, _ in results) / len(files)

    report = (
        "## Python rule benchmark\n\n"
        f"| Files | Lines | Rule time per file | Rule time per 1,000 lines | Budget |\n"
        f"| ----- | ----- | ------------------ | ------------------------- | ------ |\n"
        f"| {len(files)} | {lines} | {per_file:.3f} ms | {per_kloc:.2f} ms | "
        f"{'-' if args.budget is None else f'{args.budget:g} ms'} |\n"
    )
    print(report)
    if args.out is not None:
        args.out.mkdir(parents=True, exist_ok=True)
        (args.out / "report.md").write_text(report, encoding="utf-8")
    if args.budget is not None and per_kloc > args.budget:
        print(
            f"Over budget: {per_kloc:.2f} ms > {args.budget:g} ms per 1,000 lines", file=sys.stderr
        )
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
