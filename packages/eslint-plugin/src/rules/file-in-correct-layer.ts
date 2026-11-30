import { createRule } from "../utils/create-rule.js";
import { getContextLayerInfo } from "../utils/layers.js";

export const fileInCorrectLayer = createRule({
  name: "file-in-correct-layer",
  meta: {
    type: "suggestion",
    docs: {
      description:
        "Require each file kind (the `kind` in `name.kind.ts`) to live in the layer that owns it",
      recommended: true,
    },
    messages: {
      wrongLayer:
        "{{fileName}} is a {{kind}} and belongs in {{expected}}, not {{actual}}/. Move it, or change settings.ddd.layers if this kind belongs here.",
    },
    schema: [],
  },
  defaultOptions: [],
  create(context) {
    return {
      Program(node) {
        const { resolved, info } = getContextLayerInfo(context);
        if (!info?.normalizedKind) return;

        const owners = resolved.kindOwners.get(info.normalizedKind);
        if (!owners || owners.includes(info.layer)) return;

        context.report({
          node,
          loc: { line: 1, column: 0 },
          messageId: "wrongLayer",
          data: {
            fileName: info.fileName,
            kind: info.kind,
            expected: owners.map((layer) => `${layer.folder}/`).join(" or "),
            actual: info.layer.folder,
          },
        });
      },
    };
  },
});
