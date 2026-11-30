import { createRule } from "../utils/create-rule.js";
import { getContextLayerInfo, normalize } from "../utils/layers.js";

export const allowedLayerSubfolders = createRule({
  name: "allowed-layer-subfolders",
  meta: {
    type: "suggestion",
    docs: {
      description: "Only allow the configured sub-folders directly inside each layer folder",
      recommended: true,
    },
    messages: {
      notAllowed:
        "{{layer}}/{{folder}}/ is not an allowed folder in {{layer}}/. Allowed: {{allowed}}.",
    },
    schema: [],
  },
  defaultOptions: [],
  create(context) {
    return {
      Program(node) {
        const { info } = getContextLayerInfo(context);
        const folder = info?.folders[0];
        if (!info || folder === undefined || !info.layer.subfolders) return;
        if (info.layer.subfolders.has(normalize(folder))) return;

        context.report({
          node,
          loc: { line: 1, column: 0 },
          messageId: "notAllowed",
          data: {
            layer: info.layer.folder,
            folder,
            allowed: [...info.layer.subfolders.values()].join(", ") || "none",
          },
        });
      },
    };
  },
});
