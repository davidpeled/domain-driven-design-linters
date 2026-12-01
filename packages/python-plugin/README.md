# flake8-domain-driven-design

[![PyPI](https://img.shields.io/pypi/v/flake8-domain-driven-design)](https://pypi.org/project/flake8-domain-driven-design/)
[![Python versions](https://img.shields.io/pypi/pyversions/flake8-domain-driven-design)](https://pypi.org/project/flake8-domain-driven-design/)
[![CI](https://github.com/davidpeled/domain-driven-design-linters/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/davidpeled/domain-driven-design-linters/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/davidpeled/domain-driven-design-linters/blob/main/LICENSE)

flake8 plugin and CLI that enforce Domain-Driven Design architecture boundaries in Python: where code
lives, which layer may import which, and that dependencies go through ports.

The Python counterpart of
[`eslint-plugin-domain-driven-design`](https://github.com/davidpeled/domain-driven-design-linters/tree/main/packages/eslint-plugin),
with the same rules and layer model.

> **Pre-1.0.** Until 1.0, a minor version may change what a rule reports or rename a setting (the
> [changelog](https://github.com/davidpeled/domain-driven-design-linters/blob/main/packages/python-plugin/CHANGELOG.md) says so); a patch version only fixes bugs. Rule names and codes stay the same.

## Install

```sh
pip install "flake8-domain-driven-design[flake8]"   # flake8 plugin + ddd-lint CLI
pip install flake8-domain-driven-design             # ddd-lint CLI only
```

Requires Python 3.11 or newer. With uv: `uv add --dev "flake8-domain-driven-design[flake8]"`.

## Usage

```sh
flake8 --select DDD src/   # through flake8 (rules switch on as soon as the plugin is installed)
ddd-lint src/              # or standalone, e.g. in a Ruff-only project
```

Both read `[tool.ddd]` from the nearest `pyproject.toml` and print `path:line:col: DDD00N message`.
`# noqa: DDD003` suppresses a problem on that line in both.

Step-by-step adoption guide for an existing codebase:
[docs/python-plugin/getting-started.md](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/python-plugin/getting-started.md).
A complete service that passes every rule:
[examples/python/ordering-service](https://github.com/davidpeled/domain-driven-design-linters/tree/main/examples/python/ordering-service).

With no settings, the rules expect this layout under `src/` (any number of packages and bounded contexts):

```
src/<package>/
  domain/           contracts/ interfaces/ errors/ model/ events/ constants/
  application/      services/ interfaces/ policies/ strategies/ mappers/ jobs/ use_cases/
  infrastructure/   any sub-folders (persistence/postgres/, security/, logging/ ...)
  presentation/     controllers/ endpoints/ middlewares/ schemas/ mappers/ views/
```

Files are classified by their kind, the longest known suffix after an underscore:
`order_controller.py` is a `controller`, `postgres_user_repository.py` a `repository`,
`money_value_object.py` a `value_object`. A file without a known kind is never reported.
Tests (`test_*.py`, `*_test.py`, `conftest.py`, `tests/`) and anything outside the layer folders
(`bootstrap/`, `__main__.py`) are ignored.

## Rules

| Code   | Rule                                                                                                                                                  | What it checks                                                                       |
| ------ | ----------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------ |
| DDD001 | [file-in-correct-layer](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/python-plugin/rules/file-in-correct-layer.md)       | Each file kind lives in the layer that owns it                                       |
| DDD002 | [allowed-layer-subfolders](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/python-plugin/rules/allowed-layer-subfolders.md) | Only the configured sub-folders directly inside a layer                              |
| DDD003 | [layer-imports](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/python-plugin/rules/layer-imports.md)                       | Dependencies point inward, toward the domain                                         |
| DDD004 | [no-framework-in-domain](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/python-plugin/rules/no-framework-in-domain.md)     | The domain imports only an allow-list of packages and pure standard modules          |
| DDD005 | [service-implements-port](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/python-plugin/rules/service-implements-port.md)   | Services, repositories, adapters, gateways, resolvers and strategies subclass a port |
| DDD006 | [depend-on-ports](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/python-plugin/rules/depend-on-ports.md)                   | Application and presentation import ports, not implementations                       |
| DDD007 | [ports-types-only](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/python-plugin/rules/ports-types-only.md)                 | Port modules hold Protocols, ABCs and type declarations only                         |
| DDD008 | [no-layer-barrels](https://github.com/davidpeled/domain-driven-design-linters/blob/main/docs/python-plugin/rules/no-layer-barrels.md)                 | `__init__.py` files inside a layer do not import or re-export                        |

`DDD000` is reported at the top of a file when `[tool.ddd]` holds a value the plugin cannot use.

## Settings

Every key is optional:

```toml
[tool.ddd]
source_roots = ["src"]          # where packages live (default: src/, else the project root)
first_party = ["ordering"]      # added to the packages detected under the source roots
include_stubs = false           # also check .pyi files
select = []                     # ddd-lint only; flake8 uses its own --select / --extend-ignore
ignore = []

[tool.ddd.layers]
# presentation = false          # turn a layer off

[tool.ddd.layers.presentation]
folder = "api"                  # rename a layer folder
extra_kinds = ["serializer"]    # add file kinds (kinds = [...] replaces the list)
extra_subfolders = ["graphql"]  # add sub-folders (subfolders = [...] or "any" replaces it)

[tool.ddd.rules.no-framework-in-domain]
allow = ["typing_extensions", "pydantic"]
```

Each rule's options are listed on its doc page.

## License

MIT. See [LICENSE](https://github.com/davidpeled/domain-driven-design-linters/blob/main/packages/python-plugin/LICENSE) and [NOTICE](https://github.com/davidpeled/domain-driven-design-linters/blob/main/packages/python-plugin/NOTICE).
