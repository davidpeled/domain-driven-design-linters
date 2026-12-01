# flake8-domain-driven-design

## Unreleased

## 0.1.0

### Minor Changes

- First release: the eight rules of `eslint-plugin-domain-driven-design` for Python, with the same names and the codes `DDD001` to `DDD008`: `file-in-correct-layer`, `allowed-layer-subfolders`, `layer-imports`, `no-framework-in-domain`, `service-implements-port`, `depend-on-ports`, `ports-types-only` and `no-layer-barrels`.
- A flake8 plugin (`pip install "flake8-domain-driven-design[flake8]"`) and a standalone `ddd-lint` CLI, both configured through `[tool.ddd]` in `pyproject.toml`.
