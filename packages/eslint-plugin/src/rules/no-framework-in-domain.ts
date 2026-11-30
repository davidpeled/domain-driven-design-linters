import { createRule } from "../utils/create-rule.js";
import { importListeners, isInternalSource, packageName } from "../utils/imports.js";
import { getContextLayerInfo } from "../utils/layers.js";
import { getDddSettings } from "../utils/settings.js";

type Options = [
  { layers?: string[]; allow?: string[]; allowNodeBuiltins?: boolean; allowTypeImports?: boolean },
];

export const noFrameworkInDomain = createRule<Options, "package">({
  name: "no-framework-in-domain",
  meta: {
    type: "problem",
    docs: {
      description:
        "Keep the domain framework-free: no third-party packages or Node built-ins except an explicit allow-list",
      recommended: true,
    },
    messages: {
      package:
        '{{layer}}/ is framework-free: "{{name}}" is not on its allow-list. Define a port in domain/interfaces/ and implement it in infrastructure/, or add the package to the rule\'s `allow` option if it is a pure library.',
    },
    defaultOptions: [
      { layers: ["domain"], allow: [], allowNodeBuiltins: false, allowTypeImports: false },
    ],
    schema: [
      {
        type: "object",
        properties: {
          layers: {
            type: "array",
            items: { type: "string" },
            description: "Layers the rule applies to.",
          },
          allow: {
            type: "array",
            items: { type: "string" },
            description:
              "Packages the layers may import (exact names; `@scope/*` allows a whole scope).",
          },
          allowNodeBuiltins: {
            type: "boolean",
            description: "Allow Node built-ins such as `node:crypto`.",
          },
          allowTypeImports: {
            type: "boolean",
            description: "Allow `import type` from any package.",
          },
        },
        additionalProperties: false,
      },
    ],
  },
  defaultOptions: [
    { layers: ["domain"], allow: [], allowNodeBuiltins: false, allowTypeImports: false },
  ],
  create(context, [options]) {
    const { info } = getContextLayerInfo(context);
    if (!info || !(options.layers ?? ["domain"]).includes(info.layer.name)) return {};

    const aliases = getDddSettings(context).aliases ?? {};
    const allow = options.allow ?? [];
    const isAllowed = (name: string): boolean =>
      allow.some(
        (entry) => entry === name || (entry.endsWith("/*") && name.startsWith(entry.slice(0, -1))),
      );

    return importListeners(({ node, source, typeOnly }) => {
      if (isInternalSource(source, aliases)) return;
      if (typeOnly && options.allowTypeImports) return;
      const name = packageName(source);
      if (options.allowNodeBuiltins && name.startsWith("node:")) return;
      if (isAllowed(name)) return;
      context.report({ node, messageId: "package", data: { layer: info.layer.folder, name } });
    });
  },
});
