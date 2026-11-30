import { createRule } from "../utils/create-rule.js";
import { importListeners, resolveImportTarget } from "../utils/imports.js";
import { getContextLayerInfo, normalize, type LayerFileInfo } from "../utils/layers.js";

type Options = [{ allow?: Record<string, string[]>; ignoreTypeImports?: boolean }];

/**
 * Which layers each layer may import. An entry is a layer name, or `layer/folder` to allow only one
 * sub-folder of that layer. Layers missing from the map are not checked.
 */
export const DEFAULT_LAYER_IMPORTS: Record<string, string[]> = {
  domain: ["domain"],
  application: ["application", "domain"],
  infrastructure: ["infrastructure", "domain", "application/interfaces"],
  presentation: ["presentation", "application", "domain"],
};

function isAllowed(target: LayerFileInfo, entries: readonly string[]): boolean {
  return entries.some((entry) => {
    const [layer, ...folders] = entry.split("/");
    if (layer !== target.layer.name) return false;
    return folders.every(
      (folder, index) => normalize(target.folders[index] ?? "") === normalize(folder),
    );
  });
}

export const layerImports = createRule<Options, "outward">({
  name: "layer-imports",
  meta: {
    type: "problem",
    docs: {
      description:
        "Enforce the dependency direction between layers: dependencies point inward, toward the domain",
      recommended: true,
    },
    messages: {
      outward:
        "{{from}}/ must not import from {{to}}/ ({{source}}). {{from}}/ may import: {{allowed}}. Dependencies point inward; depend on a port instead.",
    },
    defaultOptions: [{ allow: DEFAULT_LAYER_IMPORTS, ignoreTypeImports: false }],
    schema: [
      {
        type: "object",
        properties: {
          allow: {
            type: "object",
            additionalProperties: { type: "array", items: { type: "string" } },
            description:
              "Layer name -> layers (or `layer/folder`) it may import. Replaces the defaults for the layers given.",
          },
          ignoreTypeImports: {
            type: "boolean",
            description: "Skip `import type` and `export type` statements.",
          },
        },
        additionalProperties: false,
      },
    ],
  },
  defaultOptions: [{ allow: DEFAULT_LAYER_IMPORTS, ignoreTypeImports: false }],
  create(context, [options]) {
    const { resolved, info } = getContextLayerInfo(context);
    if (!info) return {};
    const allow = { ...DEFAULT_LAYER_IMPORTS, ...options.allow };
    const entries = allow[info.layer.name];
    if (!entries) return {};

    return importListeners(({ node, source, typeOnly }) => {
      if (typeOnly && options.ignoreTypeImports) return;
      const target = resolveImportTarget(context, resolved, source);
      if (!target || isAllowed(target, entries)) return;
      context.report({
        node,
        messageId: "outward",
        data: {
          from: info.layer.folder,
          to: [target.layer.folder, ...target.folders.slice(0, 1)].join("/"),
          source,
          allowed: entries.join(", "),
        },
      });
    });
  },
});
