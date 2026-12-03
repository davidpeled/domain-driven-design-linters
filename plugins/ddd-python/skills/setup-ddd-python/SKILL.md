---
name: setup-ddd-python
description: Add flake8-domain-driven-design (flake8 plugin or the ddd-lint CLI) to a Python project, map its package layout to the plugin's layers in pyproject.toml, and set whether DDD problems fail the run (error recommended). Use when the user wants to enforce Domain-Driven Design layer boundaries in Python, or to change how strictly the DDD codes fail.
argument-hint: "[error|warn]"
---

# Set up the DDD Python linter

[`flake8-domain-driven-design`](https://pypi.org/project/flake8-domain-driven-design/) checks that a Python
codebase follows a layered Domain-Driven Design layout (codes `DDD001` to `DDD008`). It runs as a flake8
plugin or as its own `ddd-lint` CLI; both run the same rules and read `[tool.ddd]` from the nearest
`pyproject.toml`. Full guide:
https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/python-plugin/getting-started.md

Work through the steps in order. Every step should leave the project's checks working.

## 1. Choose the severity

flake8 and `ddd-lint` have no per-rule severity: a problem either fails the run or the run is told not to fail.
If the user already named a level (in their request or as an argument: `error` or `warn`), use it. Otherwise
ask once, and recommend **error**:

| Level             | What happens                                                       | How                                                           |
| ----------------- | ------------------------------------------------------------------ | ------------------------------------------------------------- |
| `error` (default) | Any DDD problem exits 1, so CI, pre-commit and the editor flag it. | Nothing extra.                                                |
| `warn`            | Problems are printed, the run passes.                              | `flake8 --exit-zero`, or `ddd-lint src \|\| true` in CI only. |

In both cases `select` / `ignore` in `[tool.ddd]` turn single codes on or off while they are being fixed.

## 2. Inspect the project

- **Python version**: the plugin needs Python 3.11+.
- **Tooling**: `uv.lock` means uv, `poetry.lock` Poetry, `pdm.lock` PDM, otherwise pip with a
  `requirements-dev.txt` (or similar).
- **Linter**: if the project already runs flake8 (a `[flake8]` section in `setup.cfg`/`tox.ini`/`.flake8`, or a
  flake8 pre-commit hook), use the flake8 plugin. With Ruff or no linter, use `ddd-lint` next to it (Ruff has no
  plugin system; the two do not overlap).
- **Layout**: list the package folders. The defaults are below; note every difference.
- There must be a `pyproject.toml` at the project root. If there is none, ask before creating one.

## 3. Install

```sh
# flake8 projects
uv add --dev "flake8-domain-driven-design[flake8]"
poetry add --group dev "flake8-domain-driven-design[flake8]"
pip install "flake8-domain-driven-design[flake8]"   # and add it to the dev requirements file

# Ruff or no linter: drop the [flake8] extra and run ddd-lint
uv add --dev flake8-domain-driven-design
```

With flake8, check that its config does not hide the codes: if it uses `select`, add `DDD` to it (or use
`extend-select = DDD`).

## 4. Map the layout

Add a `[tool.ddd]` table to `pyproject.toml` (it also marks the project root). With no other settings the
plugin expects:

```
src/<package>/
  domain/           contracts/ interfaces/ errors/ model/ events/ constants/
  application/      services/ interfaces/ policies/ strategies/ mappers/ jobs/ use_cases/
  infrastructure/   any sub-folders
  presentation/     controllers/ endpoints/ middlewares/ schemas/ mappers/ views/
```

Files are classified by a `_kind` suffix: `order_service.py` is a service, `postgres_order_repository.py` a
repository. Files with no known suffix and code outside the layer folders are not checked.

If the project's names differ, set them instead of renaming files:

```toml
[tool.ddd]
source_roots = ["src"]            # default: src/ if it exists, else the project root
first_party = ["ordering"]        # only if your packages are not detected

[tool.ddd.layers.presentation]
folder = "api"                    # the presentation layer is called api/
extra_kinds = ["serializer"]

[tool.ddd.layers.application]
extra_kinds = ["command", "query", "handler"]
extra_subfolders = ["commands", "queries", "handlers"]
```

Every rule's options are on its page:
https://github.com/davidpeled/domain-driven-design-linters/tree/main/docs/python-plugin/rules

## 5. Wire it into the project's checks

Add it where the project already runs its linters, applying the chosen level:

- **flake8 projects**: nothing extra for `error`. For `warn`, add `--exit-zero` to the flake8 call that CI
  runs, or run a separate `flake8 --select DDD --exit-zero` step.
- **ddd-lint**: add `ddd-lint src` (use the real source folder) to CI, a Makefile/`tox`/`nox` task or
  pre-commit, next to `ruff check`. For `warn`, use `ddd-lint src || true` in CI. A pre-commit hook:

  ```yaml
  - repo: local
    hooks:
      - id: ddd-lint
        name: ddd-lint
        entry: ddd-lint
        language: system
        types: [python]
        pass_filenames: false
        args: [src]
  ```

  Skip the pre-commit hook for `warn`: a hook that never fails only adds noise.

## 6. Run it and report

Run `ddd-lint src` (or `flake8 --select DDD src`). Then tell the user:

- the level you set and where;
- how many problems were found, grouped by code;
- any settings you added to match their layout, and anything you could not map.

Do not fix the reported problems or move files unless the user asks: they are architecture decisions. If
there are many, suggest adopting codes in this order with `select`: `DDD001`, `DDD002` (moves only), `DDD008`,
`DDD004`, `DDD003`, then `DDD007`, `DDD005`, `DDD006`. `# noqa: DDD004` suppresses one line.
