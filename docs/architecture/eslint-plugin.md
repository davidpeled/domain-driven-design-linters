# ESLint plugin: design

`eslint-plugin-domain-driven-design` enforces where code lives in a DDD codebase and that dependencies go through
ports. The rules were derived from the author's own services (authentication, users and audit services,
an Obsidian plugin) and an Nx backend-module convention.

## Layers

| Layer          | Holds                                                                 | Default sub-folders                                                 |
| -------------- | --------------------------------------------------------------------- | ------------------------------------------------------------------- |
| domain         | Contracts, ports (`interfaces/`), errors, entities, value objects     | contracts, interfaces, errors, model, events, constants             |
| application    | Use cases and services, policies, business strategies, use-case ports | services, interfaces, policies, strategies, mappers, jobs, useCases |
| infrastructure | Adapters that implement ports: persistence, security, logging, config | any                                                                 |
| presentation   | Transport in and out: controllers, routers, middlewares, schemas, UI  | controllers, endpoints, middlewares, schemas, mappers, views        |

Everything else (`bootstrap/` composition root, `main.ts`, tests) is outside the rules.

## Decisions

- **Files are classified by their kind suffix** (`name.kind.ts`), the convention the author's services already
  follow and document. A file without a known kind is never reported, so adopting the plugin does not require
  renaming everything at once.
- **Casing is not enforced.** Kinds and folders compare without case, `-` or `_`, so camelCase services and
  kebab-case Nx modules both work.
- **Transport code is presentation, not application.** Controllers, routers, middlewares and request schemas
  belong in `presentation/` (decided 2026-11-30), even though the existing services keep them in `application/`.
- **Some kinds belong to several layers**: `strategy` (business strategies in application, access strategies in
  infrastructure), `mapper`, `interface` (domain and use-case ports) and `constants`.
- **Ports hold types only, contracts do not.** Files in `interfaces/` and `*.interface.ts` may not contain runtime
  code, except type guards. Contracts may hold `as const` objects and helpers, as the services' contracts do.
- **Every service, repository, adapter, gateway, resolver and strategy implements a port** imported from an
  `interfaces/` module, so callers and the DI container depend on the abstraction. The port's name need not
  match the class: one port can have several implementations (`InMemoryQueryRepository` and
  `PostgresQueryRepository` both implement `IQueryRepository`). An interface declared in the class's own file
  does not count.
- **Dependencies point inward** (added 2026-11-30): domain imports no other layer; application imports
  domain; infrastructure imports domain and only the ports of application (`application/interfaces`), never
  its use cases; presentation imports application and domain, never infrastructure. The composition root
  (`bootstrap/`) is outside the layers and wires everything. This matches the architecture tests already in
  the authentication service and the Obsidian plugin.
- **The domain is framework-free by allow-list**: any package or Node built-in imported in `domain/` is
  reported unless explicitly allowed. A deny-list of known frameworks would miss the next one.
- **Callers depend on ports**: application and presentation may not import a concrete service, repository,
  adapter, gateway, resolver or strategy, even as a type. Together with `service-implements-port` this makes
  every dependency between those classes go through an interface the DI container fills.
- **No barrels inside layers**, so imports show where a symbol lives and cycles are harder to create.
- **Everything is configurable** through `settings.ddd` (root, layer folders, kinds, sub-folders), because each
  codebase names things slightly differently.

## How the rules work

All rules share `getContextLayerInfo(context)` (`src/utils/layers.ts`), which resolves `settings.ddd` once per
settings object and classifies each file once per lint run (cached by path). Structure rules only read the path
and report at the top of the file; `ports-types-only` reads top-level statements; `service-implements-port`
reads imports and class declarations; the import rules (`layer-imports`, `no-framework-in-domain`,
`depend-on-ports`) resolve each import specifier to a layer file with `src/utils/imports.ts`, without
touching the file system. No rule needs type information, so the plugin works without
`parserOptions.project`.

## Limits

- ESLint checks one file at a time, so "this folder must exist" checks (for example every module has
  `domain/interfaces/`) are out of scope.
- Import resolution covers relative imports, directory imports and the aliases in `settings.ddd.aliases`.
  Other tsconfig path aliases are treated as packages, so `layer-imports` cannot see them.

## Performance

Rules cost about 0.1 ms per file, 2 to 6% of parse time, and scale with file count rather than file
length. See `packages/eslint-plugin/bench/BASELINE.md`; CI fails above 5 ms of rule time per 1,000 lines.

## Testing

Each rule has a RuleTester suite with valid and invalid cases taken from the shapes found in the author's
repositories. `tests/plugin.test.ts` checks every registered rule has a doc and a test. Coverage thresholds
are enforced in `npm run check`.
