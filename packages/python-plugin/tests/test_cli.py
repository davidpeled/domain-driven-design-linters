from __future__ import annotations

import pytest

from flake8_ddd.cli import main
from tests.conftest import Project


def run(capsys: pytest.CaptureFixture[str], *args: str) -> tuple[int, str, str]:
    code = main(list(args))
    out, err = capsys.readouterr()
    return code, out, err


def test_clean_project(project: Project, capsys: pytest.CaptureFixture[str]) -> None:
    project.write("src/app/domain/model/order_entity.py", "from dataclasses import dataclass\n")
    assert run(capsys, str(project.root)) == (0, "", "")


def test_reports_and_exit_code(project: Project, capsys: pytest.CaptureFixture[str]) -> None:
    project.write("src/app/application/order_controller.py", "")
    project.write("src/app/domain/model/order_entity.py", "import os\n")
    project.write(".venv/lib/app/domain/model/x_entity.py", "import os\n")
    project.write("src/app/node_modules/domain/model/x_entity.py", "import os\n")
    code, out, err = run(capsys, str(project.root / "src"))
    assert code == 1
    lines = out.splitlines()
    assert len(lines) == 2
    assert lines[0].endswith("order_controller.py:1:1: DDD001 " + lines[0].split("DDD001 ")[1])
    assert ":1:1: DDD004 " in lines[1]
    assert "2 problems" in err


def test_single_file_and_singular_summary(
    project: Project, capsys: pytest.CaptureFixture[str]
) -> None:
    path = project.write("src/app/domain/model/order_entity.py", "import os\n")
    code, _out, err = run(capsys, str(path))
    assert code == 1
    assert "1 problem\n" in err


def test_select_and_ignore(project: Project, capsys: pytest.CaptureFixture[str]) -> None:
    project.write("src/app/application/order_controller.py", "")
    project.write("src/app/domain/model/order_entity.py", "import os\n")
    root = str(project.root)
    assert "DDD001" not in run(capsys, root, "--select", "ddd004")[1]
    assert "DDD004" not in run(capsys, root, "--ignore", "DDD004, ")[1]
    project.configure('ignore = ["DDD001"]')
    assert "DDD001" not in run(capsys, root)[1]
    project.configure('select = ["DDD001"]')
    assert "DDD004" not in run(capsys, root)[1]


def test_noqa(project: Project, capsys: pytest.CaptureFixture[str]) -> None:
    project.write(
        "src/app/domain/model/order_entity.py",
        """\
        import os  # noqa
        import sys  # noqa: DDD004
        import json  # NOQA:E501,DDD004
        import logging  # noqa: E501
        import re
        """,
    )
    code, out, _err = run(capsys, str(project.root))
    assert code == 1
    assert [line.split(":")[1] for line in out.splitlines()] == ["4"]


def test_syntax_and_config_errors(project: Project, capsys: pytest.CaptureFixture[str]) -> None:
    project.write("src/app/domain/model/order_entity.py", "def (:\n")
    code, out, _err = run(capsys, str(project.root))
    assert code == 1
    assert "E999 SyntaxError" in out
    project.write("src/app/domain/model/order_entity.py", "")
    project.configure("bogus = 1")
    code, out, _err = run(capsys, str(project.root))
    assert code == 1
    assert "DDD000" in out


def test_missing_path(capsys: pytest.CaptureFixture[str]) -> None:
    code, _out, err = run(capsys, "does/not/exist")
    assert code == 2
    assert "no such file or folder" in err


def test_list_rules(capsys: pytest.CaptureFixture[str]) -> None:
    code, out, _err = run(capsys, "--list-rules")
    assert code == 0
    assert len(out.splitlines()) == 8
    assert out.startswith("DDD001  file-in-correct-layer")
