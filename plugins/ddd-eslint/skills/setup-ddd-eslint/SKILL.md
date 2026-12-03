---
name: setup-ddd-eslint
description: Add eslint-plugin-domain-driven-design to a TypeScript or JavaScript project, map its folder layout to the plugin's layers, and set the rule severity the user chooses (error recommended). Use when the user wants to enforce Domain-Driven Design layer boundaries with ESLint, or to change how strictly the ddd/* rules fail.
argument-hint: "[error|warn]"
---

# Set up the DDD ESLint plugin

[`eslint-plugin-domain-driven-design`](https://www.npmjs.com/package/eslint-plugin-domain-driven-design) checks
that a codebase follows a layered Domain-Driven Design layout: each file kind lives in the right layer,
dependencies point inward, the domain stays free of frameworks, and callers depend on ports. Full docs:
https://github.com/davidpeled/domain-driven-design-linters/tree/main/packages/eslint-plugin

Work through the steps in order. Every step should leave the project's lint run working.

## 1. Choose the severity

If the user already named a level (in their request or as an argument: `error` or `warn`), use it. Otherwise
ask once, and recommend **error**:

| Level             | What happens                                                         | When to pick it                                        |
| ----------------- | -------------------------------------------------------------------- | ------------------------------------------------------ |
| `error` (default) | A violation fails `eslint` with exit code 1, so CI and hooks fail.   | Recommended: architecture rules only help if enforced. |
| `warn`            | Violations are printed but the run passes (unless `--max-warnings`). | Adopting the rules in a large codebase step by step.   |

The user can also turn single rules `off` while they fix them, whichever level they pick.

## 2. Inspect the project

Before changing anything, find out:

- **Package manager**: `pnpm-lock.yaml` means pnpm, `yarn.lock` yarn, `bun.lockb`/`bun.lock` bun, otherwise npm.
  In a monorepo, install into the package that holds the code (or the root, if lint config lives there).
- **ESLint version and config**: the plugin needs ESLint 9 or 10 with a flat config (`eslint.config.js`,
  `.mjs`, `.cjs` or `.ts`). If the project still uses `.eslintrc*`, stop and tell the user it must migrate to a
  flat config first (`npx @eslint/migrate-config .eslintrc.json`); do not migrate without their go-ahead.
- **TypeScript parsing**: for `.ts` files there must be a config that parses TypeScript, usually
  `typescript-eslint`. If none is set up, add `typescript-eslint` too.
- **Layout**: list the source folders. The plugin's defaults are below; note every difference.

## 3. Install

```sh
npm install --save-dev eslint-plugin-domain-driven-design   # or: pnpm add -D / yarn add -D / bun add -d
```

Add `eslint` (and `typescript-eslint` if needed) only if they are not already dependencies.

## 4. Add the plugin to the flat config

Add the preset after the configs that set up parsing:

```js
// eslint.config.js
import ddd from "eslint-plugin-domain-driven-design";
import tseslint from "typescript-eslint";

export default [
  ...tseslint.configs.recommended, // whatever the project already has
  ddd.configs.recommended, // every rule at "error"
];
```

`ddd.configs.recommended` turns every rule on at `error`. For **warn**, add this right after it:

```js
  {
    rules: Object.fromEntries(Object.keys(ddd.rules).map((rule) => [`ddd/${rule}`, "warn"])),
  },
```

To switch one rule off or change its level, add a later entry such as
`{ rules: { "ddd/depend-on-ports": "off" } }`. Keep the project's existing style (CommonJS, `defineConfig`,
TypeScript config file) rather than rewriting the file.

## 5. Map the layout

With no settings, the rules expect this layout, in any number of modules, each with its own `src/`:

```
src/
  domain/           contracts/ interfaces/ errors/ model/ events/ constants/
  application/      services/ interfaces/ policies/ strategies/ mappers/ jobs/ useCases/
  infrastructure/   any sub-folders
  presentation/     controllers/ endpoints/ middlewares/ schemas/ mappers/ views/
```

Files are classified by the last dot-separated part of their name: `user.controller.ts` is a `controller`,
`postgresUser.repository.ts` a `repository`. Files outside the layer folders (`bootstrap/`, `main.ts`, tests)
are ignored.

If the project's names differ, set `settings.ddd` instead of renaming files (every field is optional):

```js
  {
    settings: {
      ddd: {
        root: "src", // path segment(s) that contain the layer folders; "" = anywhere
        aliases: { "@/": "src/" }, // path aliases from tsconfig "paths"
        layers: {
          presentation: { folder: "api" }, // rename a layer folder
          application: { extraKinds: ["command", "query"] }, // add file kinds
          domain: { extraSubfolders: ["policies"] }, // add sub-folders
          infrastructure: { subfolders: ["persistence", "security"] }, // replace the list
        },
      },
    },
  },
```

Copy path aliases from `tsconfig.json` `compilerOptions.paths` into `aliases`, or imports through them are not
checked. The rule pages list every option:
https://github.com/davidpeled/domain-driven-design-linters/tree/main/docs/eslint-plugin/rules

## 6. Run it and report

Run the project's lint script (or `npx eslint .`). Then tell the user:

- the level you set and where (file and lines);
- how many `ddd/*` problems were found, grouped by rule;
- any settings you added to match their layout, and anything you could not map.

Do not fix the reported violations or move files unless the user asks: they are architecture decisions. If
there are many, suggest adopting rules in this order: `file-in-correct-layer` and `allowed-layer-subfolders`
(moves only), `no-layer-barrels`, `no-framework-in-domain`, `layer-imports`, then `ports-types-only`,
`service-implements-port` and `depend-on-ports`.
