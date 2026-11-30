# Adding the DDD linter to a Python repository

This guide takes an existing Python codebase from "no checks" to "architecture enforced in CI" with
[`flake8-domain-driven-design`](../../packages/python-plugin). Every step leaves the build green, so you
can stop at any point and keep what you have.

You need Python 3.11+ and a `pyproject.toml` at the project root (the plugin reads its settings from the
nearest one).

## 1. Install

Pick the front end that matches your tooling. Both run the same rules.

| Your project uses      | Install                                                   | Run                       |
| ---------------------- | --------------------------------------------------------- | ------------------------- |
| flake8                 | `flake8-domain-driven-design[flake8]` as a dev dependency | `flake8 --select DDD src` |
| Ruff, or no linter yet | `flake8-domain-driven-design` as a dev dependency         | `ddd-lint src`            |

```sh
uv add --dev "flake8-domain-driven-design[flake8]"     # uv
poetry add --group dev "flake8-domain-driven-design[flake8]"   # Poetry
pip install "flake8-domain-driven-design[flake8]"      # pip (add it to requirements-dev.txt)
```

Ruff has no plugin system, so in a Ruff project run `ddd-lint` next to `ruff check`; they do not
overlap.

## 2. See where you stand

Add an empty table so the plugin knows where the project root is, then run it once:

```toml
# pyproject.toml
[tool.ddd]
```

```sh
ddd-lint src
```

The output is `path:line:col: DDD00N message`. Nothing is reported for files the plugin cannot classify,
so a codebase that does not follow the layout yet produces few or no problems. That is expected: the
rules switch on file by file as the code moves into the layout.

`ddd-lint --list-rules` prints the eight rules. Each has a page under [rules/](rules).

## 3. Map your layout

With no settings, the plugin expects:

```
src/<package>/
  domain/           contracts/ interfaces/ errors/ model/ events/ constants/
  application/      services/ interfaces/ policies/ strategies/ mappers/ jobs/ use_cases/
  infrastructure/   any sub-folders
  presentation/     controllers/ endpoints/ middlewares/ schemas/ mappers/ views/
```

Layer folders are found anywhere under the source roots, so one repository can hold several bounded
contexts (`src/ordering/domain/`, `src/billing/domain/`), each checked against its own layers. Code
outside the layer folders (`bootstrap/`, `__main__.py`, `settings.py` at the package root) is not checked.
That is where the composition root goes: the one place that builds concrete classes and wires them
together.

Files are classified by a `_kind` suffix: `order_service.py` is a service, `postgres_order_repository.py`
a repository, `money_value_object.py` a value object. A file with no known suffix (`order.py`) is never
reported.

If your names differ, change the settings instead of renaming everything:

```toml
[tool.ddd]
source_roots = ["src"]            # default: src/ if it exists, else the project root
first_party = ["ordering"]        # only if your packages are not detected under the source roots

[tool.ddd.layers.presentation]
folder = "api"                    # your presentation layer is called api/
extra_kinds = ["serializer"]      # order_serializer.py belongs in api/
extra_subfolders = ["graphql"]

[tool.ddd.layers.application]
extra_kinds = ["command", "query", "handler"]
extra_subfolders = ["commands", "queries", "handlers"]

[tool.ddd.layers.infrastructure]
subfolders = ["persistence", "messaging", "http"]   # restrict infrastructure (default: any)
```

Re-run `ddd-lint src` after each change until the remaining problems are real ones.

## 4. Adopt the rules in order

Turning everything on at once in a large codebase gives a wall of problems. This order fixes the cheapest,
highest-value problems first. Use `select` in `[tool.ddd]` (for `ddd-lint`) or `--select` (for flake8) to
grow the set:

| Step | Codes                        | What you fix                                                                 |
| ---- | ---------------------------- | ---------------------------------------------------------------------------- |
| 1    | `DDD001`, `DDD002`           | Files in the wrong layer or folder. Moves only, no code changes.             |
| 2    | `DDD008`                     | Re-exports in layer `__init__.py` files. Point imports at the real module.   |
| 3    | `DDD004`                     | Frameworks in the domain. Introduce ports for I/O (clock, ids, persistence). |
| 4    | `DDD003`                     | Outward imports between layers.                                              |
| 5    | `DDD007`, `DDD005`, `DDD006` | Ports as Protocols; implementations subclass them; callers depend on ports.  |

```toml
[tool.ddd]
select = ["DDD001", "DDD002", "DDD008"]   # ddd-lint; remove the line once all rules pass
```

For problems you cannot fix yet, suppress them where they are and fix them later:

```python
from sqlalchemy.orm import Mapped  # noqa: DDD004 - moving the ORM mapping to infrastructure, ISSUE-123
```

`# noqa: DDD004` works with both flake8 and `ddd-lint`. A bare `# noqa` suppresses every code on the line.

## 5. Ports in Python

The rules expect the ports-and-adapters shape the [example service](../../examples/python/ordering-service)
uses:

```python
# src/ordering/domain/interfaces/clock_interface.py: the port, types only (DDD007)
from typing import Protocol


class Clock(Protocol):
    def now(self) -> str: ...


# src/ordering/infrastructure/system/system_clock_adapter.py: subclasses the port (DDD005)
from datetime import UTC, datetime

from ordering.domain.interfaces.clock_interface import Clock


class SystemClockAdapter(Clock):
    def now(self) -> str:
        return datetime.now(UTC).isoformat()


# src/ordering/application/services/order_service.py: depends on the port only (DDD006)
from ordering.domain.interfaces.clock_interface import Clock


class DefaultOrderService(OrderService):
    def __init__(self, clock: Clock) -> None:
        self._clock = clock


# src/ordering/bootstrap/composition_root.py: outside the layers, the only place that knows both
service = DefaultOrderService(clock=SystemClockAdapter())
```

`abc.ABC` with `@abstractmethod` works as a port too.

## 6. Allow what your domain really needs

The domain may import a short list of pure standard modules (`dataclasses`, `typing`, `enum`, `decimal`,
`datetime`, `uuid` ...). If you deliberately use a pure library in the domain, allow it by name:

```toml
[tool.ddd.rules.no-framework-in-domain]
allow = ["typing_extensions", "attrs"]
allow_stdlib = ["json"]
```

Every rule's options are listed on its [doc page](rules).

## 7. Run it everywhere

**pre-commit** (`.pre-commit-config.yaml`):

```yaml
repos:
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

With flake8 as a pre-commit hook instead, add the plugin to its dependencies:

```yaml
- repo: https://github.com/PyCQA/flake8
  rev: <the flake8 version you use>
  hooks:
    - id: flake8
      additional_dependencies: ["flake8-domain-driven-design"]
```

**GitHub Actions**:

```yaml
- uses: astral-sh/setup-uv@<pinned sha>
- run: uv sync --locked
- run: uv run ddd-lint src
```

`ddd-lint` exits 1 when it finds a problem and 2 on a usage error (a path that does not exist), so it
fails the job without extra flags.

**Editors**: any editor integration that runs flake8 (VS Code's Flake8 extension, PyCharm with a
flake8 file watcher) shows the DDD problems inline once the plugin is installed in
the same environment.

## Troubleshooting

| Symptom                                         | Cause and fix                                                                                                                      |
| ----------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------- |
| Nothing is ever reported                        | Files are not under a source root, or the layer folders have other names. Set `source_roots` or `[tool.ddd.layers.<name>] folder`. |
| `DDD004` on your own package                    | Your package was not detected as first-party (no `__init__.py` under the source root). Add it to `first_party`.                    |
| `DDD000 [tool.ddd] ...` at line 1 of every file | A setting has the wrong type or an unknown key; the message says which.                                                            |
| An import through `importlib` is not checked    | Only static `import` statements are seen. See the [design doc](../architecture/python-plugin.md#limits).                           |
| flake8 does not show `DDD` codes                | The plugin is not installed in flake8's environment, or `select`/`extend-select` in your flake8 config excludes `DDD`.             |
