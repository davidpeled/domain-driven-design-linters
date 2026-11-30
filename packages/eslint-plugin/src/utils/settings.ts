import type { TSESLint } from "@typescript-eslint/utils";

/**
 * Settings for one layer, under `settings.ddd.layers.<name>`.
 * Every field is optional; anything left out keeps the default.
 */
export interface LayerSettings {
  /** Folder name of the layer inside `root`. Defaults to the layer name. */
  folder?: string;
  /** File kinds (the `kind` in `name.kind.ts`) that belong in this layer. Replaces the defaults. */
  kinds?: string[];
  /** File kinds added to the defaults. */
  extraKinds?: string[];
  /** Sub-folders allowed directly inside the layer, or `"any"`. Replaces the defaults. */
  subfolders?: string[] | "any";
  /** Sub-folders added to the defaults. */
  extraSubfolders?: string[];
}

/**
 * Shared, plugin-wide settings, read from `settings.ddd` in the user's ESLint config:
 *
 * ```js
 * export default [{ settings: { ddd: { root: "src", layers: { presentation: { folder: "api" } } } } }];
 * ```
 */
export interface DddSettings {
  /** Path segment(s) that contain the layer folders, e.g. `"src"`. Use `""` to match layer folders anywhere. */
  root?: string;
  /**
   * Import aliases that point into the source tree, e.g. `{ "@/": "src/" }` for `import x from "@/domain/user"`.
   * Values are relative to ESLint's working directory. Alias imports are treated like relative imports.
   */
  aliases?: Record<string, string>;
  /** Per-layer overrides. Set a layer to `false` to turn it off; add a new key to define an extra layer. */
  layers?: Record<string, LayerSettings | false>;
}

export function getDddSettings(
  context: Readonly<TSESLint.RuleContext<string, readonly unknown[]>>,
): DddSettings {
  const raw = context.settings["ddd"];
  return typeof raw === "object" && raw !== null ? raw : {};
}
