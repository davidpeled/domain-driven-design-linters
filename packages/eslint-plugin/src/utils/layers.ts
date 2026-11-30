import type { TSESLint } from "@typescript-eslint/utils";
import { getDddSettings, type DddSettings, type LayerSettings } from "./settings.js";

interface LayerDefaults {
  kinds: string[];
  subfolders: string[] | "any";
}

/** Default layer layout. Every value can be overridden through `settings.ddd.layers`. */
export const DEFAULT_LAYERS: Readonly<Record<string, LayerDefaults>> = {
  domain: {
    kinds: [
      "contract",
      "interface",
      "error",
      "entity",
      "valueObject",
      "aggregate",
      "event",
      "constants",
    ],
    subfolders: ["contracts", "interfaces", "errors", "model", "events", "constants"],
  },
  application: {
    kinds: ["service", "useCase", "policy", "strategy", "mapper", "job", "interface", "constants"],
    subfolders: ["services", "interfaces", "policies", "strategies", "mappers", "jobs", "useCases"],
  },
  infrastructure: {
    kinds: [
      "repository",
      "adapter",
      "gateway",
      "factory",
      "resolver",
      "migrator",
      "healthCheck",
      "config",
      "strategy",
      "mapper",
      "client",
      "constants",
    ],
    subfolders: "any",
  },
  presentation: {
    kinds: [
      "controller",
      "router",
      "middleware",
      "schema",
      "builder",
      "mapper",
      "view",
      "modal",
      "tab",
      "constants",
    ],
    subfolders: ["controllers", "endpoints", "middlewares", "schemas", "mappers", "views"],
  },
};

export const DEFAULT_ROOT = "src";

export interface ResolvedLayer {
  name: string;
  folder: string;
  /** Normalized kind -> kind as written in the settings. */
  kinds: Map<string, string>;
  /** Normalized sub-folder -> name as written, or null when any sub-folder is allowed. */
  subfolders: Map<string, string> | null;
}

export interface ResolvedSettings {
  rootSegments: string[];
  layers: ResolvedLayer[];
  /** Normalized kind -> the layers it belongs to. */
  kindOwners: Map<string, ResolvedLayer[]>;
  /** File path -> layer info, so the rules share one classification per file. */
  fileCache: Map<string, LayerFileInfo | undefined>;
}

export interface LayerFileInfo {
  layer: ResolvedLayer;
  /** Folders between the layer folder and the file. */
  folders: string[];
  fileName: string;
  /** File name without its extension, e.g. `user.controller`. */
  baseName: string;
  /** The kind as written in the file name (`healthCheck` in `db.healthCheck.ts`), if any. */
  kind: string | undefined;
  /** The kind normalized for comparison (lower case, no `-` or `_`). */
  normalizedKind: string | undefined;
}

/** Lower-case and drop `-` / `_` so `useCase`, `use-case` and `use_case` compare equal. */
export const normalize = (value: string): string => value.toLowerCase().replace(/[-_]/g, "");

const SOURCE_EXTENSION = /\.d\.[cm]?ts$|\.[cm]?[jt]sx?$/;
const TEST_FILE = /\.(spec|test)\.[cm]?[jt]sx?$/;
const CONSTANTS = "constants";

const toMap = (values: readonly string[]): Map<string, string> =>
  new Map(values.map((value) => [normalize(value), value]));

function resolveLayer(
  name: string,
  defaults: LayerDefaults | undefined,
  overrides: LayerSettings,
): ResolvedLayer {
  const kinds = [...(overrides.kinds ?? defaults?.kinds ?? []), ...(overrides.extraKinds ?? [])];
  const baseSubfolders = overrides.subfolders ?? defaults?.subfolders ?? "any";
  const subfolders =
    baseSubfolders === "any"
      ? null
      : toMap([...baseSubfolders, ...(overrides.extraSubfolders ?? [])]);
  return { name, folder: overrides.folder ?? name, kinds: toMap(kinds), subfolders };
}

const cache = new WeakMap<object, ResolvedSettings>();
const EMPTY_SETTINGS: DddSettings = {};

export function resolveSettings(settings: DddSettings): ResolvedSettings {
  const cached = cache.get(settings);
  if (cached) return cached;

  const overrides = settings.layers ?? {};
  const names = [...new Set([...Object.keys(DEFAULT_LAYERS), ...Object.keys(overrides)])];
  const layers = names.flatMap((name) => {
    const override = overrides[name];
    if (override === false) return [];
    return [resolveLayer(name, DEFAULT_LAYERS[name], override ?? {})];
  });

  const kindOwners = new Map<string, ResolvedLayer[]>();
  for (const layer of layers) {
    for (const kind of layer.kinds.keys()) {
      kindOwners.set(kind, [...(kindOwners.get(kind) ?? []), layer]);
    }
  }

  const resolved: ResolvedSettings = {
    rootSegments: (settings.root ?? DEFAULT_ROOT).split("/").filter(Boolean),
    layers,
    kindOwners,
    fileCache: new Map(),
  };
  cache.set(settings, resolved);
  return resolved;
}

const segmentsMatch = (
  segments: readonly string[],
  at: number,
  expected: readonly string[],
): boolean => expected.every((segment, offset) => segments[at + offset] === segment);

/**
 * Locate a file within the layer layout. Returns undefined for files outside every layer
 * and for test files, which the structure rules ignore.
 */
export function getLayerFileInfo(
  filename: string,
  resolved: ResolvedSettings,
): LayerFileInfo | undefined {
  const segments = filename.replace(/\\/g, "/").split("/").filter(Boolean);
  const fileName = segments.pop();
  if (!fileName || TEST_FILE.test(fileName) || segments.includes("__tests__")) return undefined;

  const { rootSegments } = resolved;
  // Prefer the innermost match, so nested modules (src/billing/src/domain) resolve to their own layers.
  for (let index = segments.length - 1; index >= rootSegments.length; index--) {
    if (!segmentsMatch(segments, index - rootSegments.length, rootSegments)) continue;
    const layer = resolved.layers.find((candidate) => candidate.folder === segments[index]);
    if (!layer) continue;

    const baseName = fileName.replace(SOURCE_EXTENSION, "");
    const parts = baseName.split(".");
    const kind =
      parts.length > 1
        ? parts[parts.length - 1]
        : normalize(baseName) === CONSTANTS
          ? CONSTANTS
          : undefined;
    return {
      layer,
      folders: segments.slice(index + 1),
      fileName,
      baseName,
      kind,
      normalizedKind: kind === undefined ? undefined : normalize(kind),
    };
  }
  return undefined;
}

/** Settings and layer info for the file being linted. */
export function getContextLayerInfo(
  context: Readonly<TSESLint.RuleContext<string, readonly unknown[]>>,
): { resolved: ResolvedSettings; info: LayerFileInfo | undefined } {
  const settings = getDddSettings(context);
  const resolved = resolveSettings(Object.keys(settings).length ? settings : EMPTY_SETTINGS);
  const { filename } = context;
  if (!resolved.fileCache.has(filename))
    resolved.fileCache.set(filename, getLayerFileInfo(filename, resolved));
  return { resolved, info: resolved.fileCache.get(filename) };
}
