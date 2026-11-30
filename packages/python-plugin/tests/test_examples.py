"""The example service passes every rule; each violation file reports exactly its `expect` codes."""

from __future__ import annotations

import ast
import re
from pathlib import Path

import pytest

from flake8_ddd.checker import check_tree
from flake8_ddd.rules import RULES

EXAMPLES = Path(__file__).resolve().parents[3] / "examples" / "python"
SERVICE = EXAMPLES / "ordering-service" / "src"
VIOLATIONS = EXAMPLES / "ordering-service-violations" / "src"
EXPECT = re.compile(r"^# expect: (.+)$", re.MULTILINE)


def lint(path: Path) -> list[str]:
    return [
        f"{problem.code} {problem.message}"
        for problem in check_tree(path, ast.parse(path.read_text(encoding="utf-8")))
    ]


def expected(path: Path) -> list[str]:
    return sorted(
        code.strip()
        for match in EXPECT.findall(path.read_text(encoding="utf-8"))
        for code in match.split(",")
    )


def test_the_service_passes_every_rule() -> None:
    files = sorted(SERVICE.rglob("*.py"))
    assert len(files) > 30
    problems = [
        f"{path.relative_to(SERVICE)}: {problem}" for path in files for problem in lint(path)
    ]
    assert problems == []


VIOLATION_FILES = sorted(path for path in VIOLATIONS.rglob("*.py") if expected(path))


def test_violations_cover_every_rule() -> None:
    covered = {code for path in VIOLATION_FILES for code in expected(path)}
    assert covered == {rule.code for rule in RULES}


@pytest.mark.parametrize(
    "path", VIOLATION_FILES, ids=lambda path: str(path.relative_to(VIOLATIONS))
)
def test_violation_reports_exactly_its_expected_codes(path: Path) -> None:
    assert sorted({problem.split(" ", 1)[0] for problem in lint(path)}) == expected(path)
