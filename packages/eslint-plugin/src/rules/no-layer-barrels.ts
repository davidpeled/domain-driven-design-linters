import { createRule } from "../utils/create-rule.js";
import { getContextLayerInfo } from "../utils/layers.js";

export const noLayerBarrels = createRule({
  name: "no-layer-barrels",
  meta: {
    type: "suggestion",
    docs: {
      description: "Disallow `index` barrel files inside layer folders",
      recommended: true,
    },
    messages: {
      barrel:
        "Barrel files hide the layer's structure and cause import cycles. Import from the file directly instead of {{layer}}/{{path}}.",
    },
    schema: [],
  },
  defaultOptions: [],
  create(context) {
    return {
      Program(node) {
        const { info } = getContextLayerInfo(context);
        if (info?.baseName !== "index") return;
        context.report({
          node,
          loc: { line: 1, column: 0 },
          messageId: "barrel",
          data: { layer: info.layer.folder, path: [...info.folders, info.fileName].join("/") },
        });
      },
    };
  },
});
