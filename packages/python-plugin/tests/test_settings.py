from __future__ import annotations

import re
from pathlib import Path

import pytest

from flake8_ddd.layers import kind_of
from flake8_ddd.settings import ConfigError, build_settings, settings_for
from tests.conftest import Project


@pytest.mark.parametrize(
    ("module", "kind"),
    [
        ("order_service", "service"),
        ("in_memory_order_repository", "repository"),
        ("money_value_object", "value_object"),
        ("db_health_check", "health_check"),
        ("place_order_use_case", "use_case"),
        ("constants", "constants"),
        ("order", None),
        ("service", None),
        ("order__service", "service"),
    ],
)
def test_kind_of(tmp_path: Path, module: str, kind: str | None) -> None:
    assert kind_of(module, build_settings({}, tmp_path)) == kind


def test_source_roots_default_to_src_then_the_project_root(tmp_path: Path) -> None:
    assert build_settings({}, tmp_path).source_roots == (tmp_path.resolve(),)
    (tmp_path / "src").mkdir()
    assert build_settings({}, tmp_path).source_roots == (tmp_path.resolve() / "src",)
    custom = build_settings({"source_roots": ["lib", "services"]}, tmp_path)
    assert custom.source_roots == (tmp_path.resolve() / "lib", tmp_path.resolve() / "services")


def test_first_party_detection(tmp_path: Path) -> None:
    src = tmp_path / "src"
    (src / "pkg").mkdir(parents=True)
    (src / "pkg" / "__init__.py").touch()
    (src / "single.py").touch()
    (src / "not_a_package").mkdir()
    (src / ".hidden").mkdir()
    settings = build_settings({"first_party": ["extra"]}, tmp_path)
    assert settings.first_party == {"pkg", "single", "extra"}
    assert build_settings({"source_roots": ["missing"]}, tmp_path).first_party == frozenset()


@pytest.mark.parametrize(
    ("raw", "message"),
    [
        ({"unknown": 1}, "unknown key(s): unknown"),
        ({"source_roots": "src"}, "source_roots must be a list of strings"),
        ({"include_stubs": "yes"}, "include_stubs must be true or false"),
        ({"layers": []}, "layers must be a table"),
        ({"layers": {"domain": {"color": "red"}}}, "[tool.ddd.layers.domain] has unknown key"),
        ({"layers": {"domain": {"folder": ""}}}, "layers.domain.folder must be a non-empty"),
        ({"layers": {"domain": {"kinds": [1]}}}, "layers.domain.kinds must be a list"),
        ({"rules": {"layer-imports": 1}}, "rules.layer-imports must be a table"),
    ],
)
def test_config_errors(tmp_path: Path, raw: dict[str, object], message: str) -> None:
    with pytest.raises(ConfigError, match=re.escape(message)):
        build_settings(raw, tmp_path)


def test_kind_owners_and_new_layers(tmp_path: Path) -> None:
    settings = build_settings(
        {"layers": {"domain": {"kinds": ["entity"]}, "reporting": {"kinds": ["report"]}}}, tmp_path
    )
    assert [layer.name for layer in settings.kind_owners["entity"]] == ["domain"]
    assert "contract" not in settings.kind_owners
    reporting = settings.layer_by_folder("reporting")
    assert reporting is not None
    assert reporting.subfolders is None


def test_settings_for_reads_the_nearest_pyproject(project: Project) -> None:
    project.configure('source_roots = ["src"]\nfirst_party = ["other"]')
    settings = settings_for(project.write("src/app/domain/x.py"))
    assert settings.project_root == project.root.resolve()
    assert "other" in settings.first_party


def test_invalid_toml_is_a_config_problem(project: Project) -> None:
    (project.root / "pyproject.toml").write_text("[tool.ddd\n", encoding="utf-8")
    project._clear()
    assert project.codes("src/app/domain/model/order_entity.py", "") == ["DDD000"]


def test_unknown_rule_option_is_a_config_problem(project: Project) -> None:
    project.configure("[tool.ddd.rules.layer-imports]\ncolour = 1")
    problems = project.problems("src/app/domain/model/order_entity.py", "")
    assert [p.code for p in problems] == ["DDD000"]
    assert "unknown option(s): colour" in problems[0].message


@pytest.mark.parametrize(
    ("option", "message"),
    [
        ("allow = 1", "allow must be a table"),
        ("ignore_type_checking_imports = 1", "must be a boolean"),
    ],
)
def test_wrong_rule_option_type(project: Project, option: str, message: str) -> None:
    project.configure(f"[tool.ddd.rules.layer-imports]\n{option}")
    problems = project.problems("src/app/domain/model/order_entity.py", "")
    assert problems[0].code == "DDD000"
    assert message in problems[0].message


def test_wrong_list_option_type(project: Project) -> None:
    project.configure("[tool.ddd.rules.no-framework-in-domain]\nallow = [1]")
    problems = project.problems("src/app/domain/model/order_entity.py", "")
    assert "allow must be a list of strings" in problems[0].message


def test_no_pyproject_uses_the_working_directory(
    tmp_path: Path, monkeypatch: pytest.MonkeyPatch
) -> None:
    from flake8_ddd import settings as settings_module

    settings_module.clear_caches()
    monkeypatch.chdir(tmp_path)
    nowhere = tmp_path / "no-project"
    nowhere.mkdir()
    monkeypatch.setattr(settings_module, "_find_pyproject", lambda _directory: None)
    assert settings_for(nowhere / "a.py").project_root == tmp_path.resolve()
