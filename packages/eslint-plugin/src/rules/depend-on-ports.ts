import { createRule } from "../utils/create-rule.js";
import { importListeners, resolveImportTarget } from "../utils/imports.js";
import { getContextLayerInfo, normalize } from "../utils/layers.js";
import { DEFAULT_PORT_KINDS } from "./service-implements-port.js";

type Options = [{ layers?: string[]; kinds?: string[] }];

export const dependOnPorts = createRule<Options, "concrete">({
  name: "depend-on-ports",
  meta: {
    type: "suggestion",
    docs: {
      description:
        "Require application and presentation code to import ports (interfaces), not concrete services, repositories or adapters",
      recommended: true,
    },
    messages: {
      concrete:
        "Import the port, not the concrete {{kind}} ({{source}}). Depend on its interface from an interfaces/ folder and let the composition root inject the implementation.",
    },
    defaultOptions: [{ layers: ["application", "presentation"], kinds: DEFAULT_PORT_KINDS }],
    schema: [
      {
        type: "object",
        properties: {
          layers: {
            type: "array",
            items: { type: "string" },
            description: "Layers whose files must import ports instead of implementations.",
          },
          kinds: {
            type: "array",
            items: { type: "string" },
            description: "File kinds that are implementations and must not be imported directly.",
          },
        },
        additionalProperties: false,
      },
    ],
  },
  defaultOptions: [{ layers: ["application", "presentation"], kinds: DEFAULT_PORT_KINDS }],
  create(context, [options]) {
    const { resolved, info } = getContextLayerInfo(context);
    if (!info || !(options.layers ?? ["application", "presentation"]).includes(info.layer.name))
      return {};
    const kinds = new Set((options.kinds ?? DEFAULT_PORT_KINDS).map(normalize));

    return importListeners(({ node, source }) => {
      const target = resolveImportTarget(context, resolved, source);
      if (!target?.normalizedKind || !kinds.has(target.normalizedKind)) return;
      context.report({ node, messageId: "concrete", data: { kind: target.kind, source } });
    });
  },
});
