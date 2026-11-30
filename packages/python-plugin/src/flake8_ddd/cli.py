"""`ddd-lint`: the same checks as the flake8 plugin, for projects that do not use flake8."""

from __future__ import annotations

import argparse
import ast
import re
import sys
from collections.abc import Iterator, Sequence
from pathlib import Path

from . import __version__
from .checker import check_tree
from .rule import Problem
from .rules import CONFIG_ERROR_CODE, RULES
from .settings import ConfigError, settings_for

SKIPPED_DIRS = frozenset(
    {".git", ".hg", ".venv", "venv", "__pycache__", "node_modules", "build", "dist", ".tox", ".nox"}
)
NOQA = re.compile(r"#\s*noqa(?::\s*(?P<codes>[A-Z]+[0-9]+(?:[,\s]+[A-Z]+[0-9]+)*))?", re.IGNORECASE)


def iter_files(paths: Sequence[Path], include_stubs: bool = False) -> Iterator[Path]:
    suffixes = {".py", ".pyi"} if include_stubs else {".py"}
    for path in paths:
        if path.is_file():
            yield path
            continue
        for child in sorted(path.rglob("*")):
            if any(
                part in SKIPPED_DIRS or part.startswith(".")
                for part in child.parts[len(path.parts) :]
            ):
                continue
            if child.suffix in suffixes and child.is_file():
                yield child


def suppressed(problem: Problem, lines: Sequence[str]) -> bool:
    if problem.line > len(lines):
        return False
    match = NOQA.search(lines[problem.line - 1])
    if match is None:
        return False
    codes = match.group("codes")
    if codes is None:
        return True
    return problem.code in {code.upper() for code in re.split(r"[,\s]+", codes) if code}


def lint_file(path: Path, select: Sequence[str], ignore: Sequence[str]) -> list[Problem]:
    source = path.read_text(encoding="utf-8")
    try:
        tree = ast.parse(source, filename=str(path))
    except SyntaxError as error:
        return [
            Problem(error.lineno or 1, (error.offset or 1) - 1, "E999", f"SyntaxError: {error.msg}")
        ]
    try:
        settings = settings_for(path)
    except ConfigError as error:
        return [Problem(1, 0, CONFIG_ERROR_CODE, str(error))]
    problems = check_tree(
        path,
        tree,
        settings=settings,
        select=select or settings.select,
        ignore=ignore or settings.ignore,
    )
    lines = source.splitlines()
    return [problem for problem in problems if not suppressed(problem, lines)]


def _codes(value: str) -> list[str]:
    return [code.strip().upper() for code in value.split(",") if code.strip()]


def parse_args(argv: Sequence[str] | None) -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        prog="ddd-lint",
        description="Check Domain-Driven Design architecture boundaries. Settings come from "
        "[tool.ddd] in the nearest pyproject.toml.",
    )
    parser.add_argument("paths", nargs="*", type=Path, default=[Path()], help="files or folders")
    parser.add_argument(
        "--select", type=_codes, default=[], help="codes to check, e.g. DDD003,DDD004"
    )
    parser.add_argument("--ignore", type=_codes, default=[], help="codes to skip")
    parser.add_argument("--list-rules", action="store_true", help="print the rules and exit")
    parser.add_argument("--version", action="version", version=f"%(prog)s {__version__}")
    return parser.parse_args(argv)


def main(argv: Sequence[str] | None = None) -> int:
    args = parse_args(argv)
    if args.list_rules:
        for rule in RULES:
            print(f"{rule.code}  {rule.name:<26}{rule.description}")
        return 0

    missing = [path for path in args.paths if not path.exists()]
    if missing:
        print(f"ddd-lint: no such file or folder: {', '.join(map(str, missing))}", file=sys.stderr)
        return 2

    count = 0
    for path in iter_files(args.paths):
        for problem in lint_file(path, args.select, args.ignore):
            count += 1
            print(f"{path}:{problem.line}:{problem.col + 1}: {problem.text()}")
    if count:
        print(f"\n{count} problem{'s' if count != 1 else ''}", file=sys.stderr)
    return 1 if count else 0


if __name__ == "__main__":  # pragma: no cover
    sys.exit(main())
