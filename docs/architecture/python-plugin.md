# Python plugin: design

Status: implemented in `packages/python-plugin` (2026-11-30), version 0.1.0, not yet published to PyPI
([TODO](../../README.md#todo-publish-the-python-plugin-to-pypi)).
How to adopt it in a project: [docs/python-plugin/getting-started.md](../python-plugin/getting-started.md).

`flake8-domain-driven-design` brings the rules of [`eslint-plugin-domain-driven-design`](eslint-plugin.md) to
Python: it enforces where code lives in a DDD codebase and that dependencies go through ports. The layers,
the rules and the reasons behind them are the same as in the ESLint plugin; this document covers only what
changes for Python and why. Read [eslint-plugin.md](eslint-plugin.md) first.

## Goals

- Same eight rules, same layer model, same defaults where Python allows it.
- Runs inline in the editor and in CI through flake8, and through a small standalone CLI for projects that
  do not use flake8 (most Ruff-only projects).
- No type checker or import of the user's code: rules read the syntax tree (`ast`) and file paths only, as
  the ESLint rules need no type information.
- Every layout default stays overridable through `[tool.ddd]` in `pyproject.toml`.

Non-goals: a Ruff plugin (Ruff has no plugin system), a Pylint plugin (astroid inference is not needed and
costs speed), and checks that need the whole project at once (see [Limits](#limits)).

## Host and packaging

| Concern      | Choice                                                                                               |
| ------------ | ---------------------------------------------------------------------------------------------------- |
| Engine       | flake8 plugin (`flake8.extension` entry point, `DDD` code prefix) over the stdlib `ast` module       |
| Standalone   | `ddd-lint [paths...]` console script, same checks and output format, exit code 1 on any problem      |
| Python       | 3.11 to 3.14 (3.11 for `tomllib`)                                                                    |
| Runtime deps | none beyond flake8 itself (an optional extra, so the CLI installs without it)                        |
| Build        | `hatchling`, `src/` layout, `py.typed`                                                               |
| Dev tooling  | `uv` for environments, `pytest` + `coverage` (branch, thresholds enforced), `ruff`, `mypy --strict`  |
| Package      | `flake8-domain-driven-design` on PyPI, import package `flake8_ddd`                                   |
| Release      | PyPI trusted publishing with attestations from a `release-python.yml` workflow, on a `python-v*` tag |

flake8 plugins conventionally start with `flake8-`, which is how users find them. The CLI exists because
flake8 is not universal any more; both front ends call the same `check_file(path, tree, settings)` core.

## Repository layout

```
packages/python-plugin/
  pyproject.toml
  src/flake8_ddd/
    __init__.py            version only
    plugin.py              flake8 entry point (class with `name`, `version`, `run()`)
    cli.py                 ddd-lint
    settings.py            [tool.ddd] loading and defaults (the counterpart of layers.ts + settings.ts)
    layers.py              file classification, cached per path
    imports.py             import resolution to layer files
    rules/                 one module per rule, registered in rules/__init__.py
  tests/
    rules/                 one test module per rule, valid and invalid cases
    test_plugin.py         every rule has a doc, a test and a violation fixture
    test_examples.py       lints examples/python/*
docs/python-plugin/rules/  one doc page per rule
examples/python/
  ordering-service/              passes every rule
  ordering-service-violations/   one file per rule, headed `# expect: DDD00N`
```

`packages/python-plugin` is not an npm workspace. The root `npm run check` stays JavaScript-only; Python
has its own gate (see [CI](#ci)).

## Layers

Same four layers, same default sub-folders, same "everything else is outside the rules" boundary
(`bootstrap/`, `main.py`, `__main__.py`, tests). Kinds are written in `snake_case`:

| Layer          | Default kinds                                                                                                        |
| -------------- | -------------------------------------------------------------------------------------------------------------------- |
| domain         | contract, interface, error, entity, value_object, aggregate, event, constants                                        |
| application    | service, use_case, policy, strategy, mapper, job, interface, constants                                               |
| infrastructure | repository, adapter, gateway, factory, resolver, migrator, health_check, config, strategy, mapper, client, constants |
| presentation   | controller, router, middleware, schema, builder, mapper, view, constants                                             |

The TS-only presentation kinds `modal` and `tab` (from the Obsidian plugin) are left out of the defaults.
Kinds and folders still compare without case, `-` or `_`, so `use_case` matches a `useCases` setting.

Ignored files: `test_*.py`, `*_test.py`, `conftest.py`, anything under a `tests/` or `test/` folder,
`py.typed`, and stub files (`*.pyi`) unless `include_stubs = true`.

## Decisions

### Files are classified by a `_kind` suffix, not a `.kind` suffix

`order.service.py` is not an importable module name, so the ESLint convention cannot carry over. The kind is
the **longest known kind at the end of the module name, after an underscore**:

| File                            | Kind          |
| ------------------------------- | ------------- |
| `order_service.py`              | service       |
| `in_memory_order_repository.py` | repository    |
| `money_value_object.py`         | value_object  |
| `db_health_check.py`            | health_check  |
| `constants.py`                  | constants     |
| `order.py`                      | none, ignored |

Longest match matters: `money_value_object` must resolve to `value_object`, not `object`. As in TS, a file
with no known kind is never reported, so adoption does not require renaming everything at once.

Classes are not used for classification: a module can hold several classes, and the path is cheaper to read
than the tree.

### Layer folders are found under source roots, not directly under `root`

Python projects usually put a package between `src/` and the layers (`src/ordering/domain/`). The ESLint
plugin requires the layer folder to sit directly under `root`; here, the layer folder is the **innermost
folder under a source root whose name matches a layer**, so `src/ordering/domain/model/order_entity.py`
resolves to `domain` with folders `["model"]`. Source roots default to `["src"]`, falling back to the
project root when there is no `src/`. Nested bounded contexts (`src/ordering/billing/domain/`) resolve to
their own layers, as in TS.

### Imports are resolved by module name, with first-party packages detected

TypeScript imports are relative paths; Python imports are usually absolute module names. To resolve
`from ordering.domain.interfaces.clock_interface import Clock`, the plugin maps module names to files:

- **Relative imports** (`from ..domain.model import order_entity`) resolve against the importing file's
  package.
- **Absolute imports** whose top-level name is a **first-party package** resolve to a file under a source
  root. First-party packages are the directories with an `__init__.py` directly under a source root, plus
  any listed in `first_party`.
- **Everything else** is a third-party package or the standard library (told apart with
  `sys.stdlib_module_names`).

Resolution never imports the user's code and never reads files other than to check that a directory exists
(cached). This replaces `settings.ddd.aliases`, which has no Python counterpart.

### Imports under `if TYPE_CHECKING:` count

The ESLint rules report a concrete class "even as a type". The Python equivalent is a type-only import under
`TYPE_CHECKING`, and it counts the same way: a type annotation naming `OrderService` still couples the
caller to the concrete class. Imports inside functions count too; the whole tree is walked, not only the
top level.

### Ports are `Protocol` or `ABC` classes, and implementations subclass them

Python has no `interface` keyword. A port is a class that subclasses `typing.Protocol` or `abc.ABC`, in an
`interfaces/` folder or an `*_interface.py` module.

`Protocol` is structural, so a class satisfies a port without naming it. `DDD005` (service-implements-port)
still requires the class to **subclass the port explicitly**: the dependency is then visible in the code, and
mypy or Pyright check the implementation against the port at its definition instead of at the first call
site. Subclassing a `Protocol` is legal and does not turn the class into a protocol.

### Ports hold types only

Mirrors `ports-types-only`. In an `interfaces/` module or `*_interface.py`, allowed top-level statements are:

- imports, `from __future__ import annotations`, docstrings, `__all__`;
- type aliases (`type X = ...`, `X: TypeAlias = ...`), `TypeVar`, `ParamSpec`, `TypeVarTuple`, `NewType`;
- `Protocol` / `ABC` classes whose methods have only a docstring and `...`, `pass` or
  `raise NotImplementedError` as their body, and class-level annotations without values;
- `@dataclass` / `TypedDict` / `NamedTuple` request and response shapes: fields (with or without
  defaults) and no methods;
- type guards: functions annotated `-> TypeGuard[...]` or `-> TypeIs[...]` (the same exception as TS).

Anything else (other functions, module-level values, methods with logic, concrete classes) is reported.

### The domain allows a small, pure part of the standard library by default

The rule stays an allow-list, as in TS. But Python cannot model a domain without `dataclasses`, `typing`
or `enum`, the way TS can without any import, so the default allow-list is a short set of pure, side-effect
free standard modules:

`__future__`, `abc`, `collections.abc`, `dataclasses`, `datetime`, `decimal`, `enum`, `fractions`,
`functools`, `itertools`, `math`, `operator`, `re`, `typing`, `uuid`.

Everything else is reported, including I/O and runtime modules from the standard library (`os`, `sys`,
`logging`, `json`, `sqlite3`, `http`, `asyncio`, `random`, `time`), the counterpart of `node:*` built-ins.
`typing_extensions` is a package, not part of the standard library, and must be allowed explicitly.
`uuid` is allowed for the `UUID` type; generating IDs belongs behind an `IdGenerator` port, which is a
review concern, not a lint one.

### `__init__.py` files inside a layer must be empty

Python needs `__init__.py` for regular packages, so the TS rule "no index files in a layer" becomes "no
re-exports": an `__init__.py` inside a layer may not import anything (`from __future__` aside). Each
import is reported; other content (a docstring, `__all__ = []`) is left alone. Namespace packages (no
`__init__.py`) are fine.

### Rule codes

flake8 needs codes of letters and digits. Each rule gets a stable code; the kebab name stays in messages and
docs so the two plugins read the same.

| Code   | Rule                     | Reads                              |
| ------ | ------------------------ | ---------------------------------- |
| DDD001 | file-in-correct-layer    | path                               |
| DDD002 | allowed-layer-subfolders | path                               |
| DDD003 | layer-imports            | imports                            |
| DDD004 | no-framework-in-domain   | imports                            |
| DDD005 | service-implements-port  | imports, class bases               |
| DDD006 | depend-on-ports          | imports                            |
| DDD007 | ports-types-only         | top-level statements, class bodies |
| DDD008 | no-layer-barrels         | `__init__.py` statements           |

`DDD000` is reserved for configuration errors: an unknown key or a value of the wrong type in
`[tool.ddd]` is reported once at the top of each checked file, with a message naming the key, instead of
crashing flake8.

Codes never change meaning and are never reused. Path-only problems are reported at line 1, column 0, as
the TS structure rules report at the top of the file. `# noqa: DDD003` works through flake8; the CLI
honours the same comments.

Dependency direction for DDD003 is unchanged: domain imports no other layer; application imports domain;
infrastructure imports domain and only `application/interfaces`; presentation imports application and
domain, never infrastructure.

## Configuration

flake8 does not read `pyproject.toml`, so the plugin reads `[tool.ddd]` itself from the nearest
`pyproject.toml` above the linted file (cached per project). Keys mirror `settings.ddd` in `snake_case`:

```toml
[tool.ddd]
source_roots = ["src"]              # where packages live
first_party = ["ordering"]          # added to the detected first-party packages
include_stubs = false

[tool.ddd.layers.presentation]
folder = "api"                      # rename a layer folder
extra_kinds = ["serializer"]
extra_subfolders = ["graphql"]

[tool.ddd.layers.infrastructure]
subfolders = "any"

[tool.ddd.layers.reporting]         # a new layer
kinds = ["report"]
subfolders = ["reports"]

[tool.ddd.rules.no-framework-in-domain]
layers = ["domain"]
allow = ["typing_extensions", "pydantic"]
allow_stdlib = ["json"]             # added to the default stdlib allow-list
stdlib = ["typing", "dataclasses"]  # replaces the default stdlib allow-list
allow_type_checking_imports = false # true allows any import under `if TYPE_CHECKING:`
```

Setting a layer to `false` (`[tool.ddd.layers] presentation = false`) turns it off. Rule options use the
same names as the ESLint options, in `snake_case`. Rules are switched on and off with flake8's usual
`--select` / `--extend-ignore`, or `select` / `ignore` under `[tool.ddd]` for the CLI.

## How the rules work

flake8 hands each plugin the parsed tree and the file name. `layers.py` classifies the file once per path
and `settings.py` loads the project settings once per `pyproject.toml`; every rule reads that shared result,
the counterpart of `getContextLayerInfo`. The import rules share one pass that collects every `Import` and
`ImportFrom` node with its `TYPE_CHECKING` flag, resolved through `imports.py`. Files outside every layer
return before any tree walk, so unrelated code pays almost nothing.

Rule code never parses paths directly; it only uses the classification, as in the ESLint plugin.

`from package import name` is ambiguous in Python: `name` can be a submodule or an attribute. The resolver
checks whether `package/name.py` or `package/name/` exists and, if so, resolves to the submodule; otherwise
the import resolves to `package`. These existence checks and the first-party detection are the only file
system reads, and they are cached. A first-party import whose target does not exist still resolves (to
`package/module.py`), so the rules work on partial checkouts and in tests.

The import walk visits statement bodies only (`body`, `orelse`, `finalbody`, handlers and `match` cases),
never expressions, because imports are always statements. With directory resolution cached, the plugin
costs about 0.13 ms per file; see `packages/python-plugin/bench/BASELINE.md`.

## Example service

`examples/python/ordering-service/` is the same ordering service as the TypeScript example, in idiomatic
Python (stdlib `http.server` in presentation, no third-party dependencies):

```
src/ordering/
  domain/
    contracts/order_contract.py               frozen dataclasses and a StrEnum
    errors/domain_error.py
    interfaces/                               ports: order_repository_interface.py,
                                              clock_interface.py, id_generator_interface.py
    model/order_entity.py                     the Order aggregate
    model/money_value_object.py
  application/
    interfaces/order_service_interface.py     OrderService, OrderNotifier ports
    services/order_service.py                 DefaultOrderService(OrderService)
    policies/order_size_policy.py
  infrastructure/
    persistence/in_memory/in_memory_order_repository.py
    system/system_clock_adapter.py, uuid_id_generator_adapter.py
    notifications/console_order_notifier_adapter.py
    config/environment_config.py
  presentation/
    controllers/order_controller.py
    endpoints/order_router.py
    middlewares/error_handler_middleware.py
    schemas/place_order_schema.py
    http_server_builder.py
  bootstrap/composition_root.py
  __main__.py
```

`examples/python/ordering-service-violations/` holds one file per rule, each starting with
`# expect: DDD00N`. `tests/test_examples.py` lints the service and expects zero problems, then lints each
violation file and expects exactly the codes in its `expect` comment, and fails if a registered rule has no
violation file. The example also type-checks with `mypy --strict`.

## CI

- A `python` job in `ci.yml`, on Python 3.11 and 3.14: `uv sync --locked`, `ruff format --check`,
  `ruff check`, `mypy` (strict), `mypy --strict` on the example service, `pytest` under `coverage` (95%
  branch coverage), `uv build` and a wheel-size budget (60 kB). Added to the `PR checks` aggregate so
  branch protection covers it.
- A `python-bench` job runs `bench/run.py` on 1,000 generated files and fails above 5 ms of rule time per
  1,000 lines, the ESLint plugin's budget. Baseline: `packages/python-plugin/bench/BASELINE.md`.
- `security.yml`: a `pip-audit` job on the exported lock file; CodeQL gains `python`; OSV-Scanner reads
  `uv.lock`; Dependabot updates it weekly.
- Changesets is npm-only. Python releases are versioned in `pyproject.toml`, noted in
  `packages/python-plugin/CHANGELOG.md`, and published on a `python-v*` tag by `release-python.yml`
  (trusted publishing, a `pypi` environment).
- No license gate for Python: the package has no runtime dependencies (flake8 is an optional extra the
  user installs themselves), so there is nothing it would redistribute.

## Limits

- One file at a time, as with ESLint: "this folder must exist" checks are out of scope.
- Only static `import` statements are seen. `importlib.import_module("...")`, `__import__` and imports
  built from strings are not checked.
- Re-exports through first-party packages outside the layers (a top-level `ordering/__init__.py` that
  re-exports a service) hide the real target; the import resolves to that `__init__.py` and is not
  classified.
- Structural typing means DDD006 sees which module a caller imports, not what object it is handed at
  runtime. The composition root stays the only place that knows concrete classes, and that is not checked.
- Stub-only (`.pyi`) packages and editable installs with custom import hooks are not resolved.

## Rollout

All eight rules shipped together in 0.1.0 with docs, tests and violation fixtures. Remaining before the
first PyPI release: the one-time trusted-publisher setup in CONTRIBUTING.md, then a `python-v0.1.0` tag.

## Open questions

- Should the package also ship a `ddd-lint --format=sarif` output for GitHub code scanning?
- Should the default domain allow-list include `typing_extensions`, which nearly every typed project uses on
  Python 3.11?
- Is `DefaultOrderService` the right naming in the example, or should ports take an `I` prefix
  (`IOrderService`) as in TS? PEP 8 has no convention for it; the doc currently follows the common Python
  style of naming the port after the role.
