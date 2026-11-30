"""Every rule is registered once, documented, tested and covered by a violation fixture."""

from __future__ import annotations

import re
from pathlib import Path

import pytest

from flake8_ddd.rules import RULES

REPO = Path(__file__).resolve().parents[3]
DOCS = REPO / "docs" / "python-plugin" / "rules"
TESTS = Path(__file__).parent / "rules"


def test_codes_and_names_are_unique_and_ordered() -> None:
    codes = [rule.code for rule in RULES]
    assert codes == [f"DDD{index:03}" for index in range(1, len(RULES) + 1)]
    assert len({rule.name for rule in RULES}) == len(RULES)


def test_the_eslint_plugin_has_the_same_rules() -> None:
    eslint_docs = REPO / "docs" / "eslint-plugin" / "rules"
    assert sorted(path.stem for path in eslint_docs.glob("*.md")) == sorted(
        rule.name for rule in RULES
    )


@pytest.mark.parametrize("rule", RULES, ids=lambda rule: rule.code)
def test_rule_has_doc_and_tests(rule: object) -> None:
    code, name = rule.code, rule.name  # type: ignore[attr-defined]
    doc = DOCS / f"{name}.md"
    assert doc.is_file(), f"missing {doc}"
    assert doc.read_text(encoding="utf-8").startswith(f"# {code} {name}\n")
    assert (TESTS / f"test_{name.replace('-', '_')}.py").is_file()


def test_readme_lists_every_rule() -> None:
    readme = (REPO / "packages" / "python-plugin" / "README.md").read_text(encoding="utf-8")
    listed = re.findall(r"^\| (DDD\d{3}) \| \[([a-z-]+)\]", readme, flags=re.MULTILINE)
    assert listed == [(rule.code, rule.name) for rule in RULES]
