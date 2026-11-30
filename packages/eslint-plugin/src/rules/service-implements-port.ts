import { AST_NODE_TYPES, type TSESTree } from "@typescript-eslint/utils";
import { createRule } from "../utils/create-rule.js";
import { getContextLayerInfo, normalize } from "../utils/layers.js";

type Options = [{ kinds?: string[]; portSources?: string[] }];

export const DEFAULT_PORT_KINDS = [
  "service",
  "repository",
  "adapter",
  "gateway",
  "resolver",
  "strategy",
];
export const DEFAULT_PORT_SOURCES = ["(^|/)interfaces(/|$)", "\\.interface(\\.[cm]?[jt]s)?$"];

/** The identifier an `implements` entry starts with: `IFoo` in `IFoo<T>`, `ports` in `ports.IFoo`. */
function rootIdentifier(expression: TSESTree.Expression): string | undefined {
  let current: TSESTree.Node = expression;
  while (current.type === AST_NODE_TYPES.MemberExpression) current = current.object;
  return current.type === AST_NODE_TYPES.Identifier ? current.name : undefined;
}

export const serviceImplementsPort = createRule<Options, "missingPort" | "notAPort">({
  name: "service-implements-port",
  meta: {
    type: "suggestion",
    docs: {
      description:
        "Require service, repository, adapter, gateway, resolver and strategy classes to implement a port imported from an `interfaces/` folder",
      recommended: true,
    },
    messages: {
      missingPort:
        "{{name}} must implement a port (an interface from an interfaces/ folder) so callers and the DI container depend on the abstraction, not on this class.",
      notAPort:
        "{{name}} implements {{interfaces}}, but none of them is a port imported from an interfaces/ folder. Move the interface there and import it.",
    },
    defaultOptions: [{ kinds: DEFAULT_PORT_KINDS, portSources: DEFAULT_PORT_SOURCES }],
    schema: [
      {
        type: "object",
        properties: {
          kinds: {
            type: "array",
            items: { type: "string" },
            description:
              "File kinds (the `kind` in `name.kind.ts`) whose classes must implement a port.",
          },
          portSources: {
            type: "array",
            items: { type: "string" },
            description:
              "Regular expressions; an import whose source matches one of them counts as a port.",
          },
        },
        additionalProperties: false,
      },
    ],
  },
  defaultOptions: [{ kinds: DEFAULT_PORT_KINDS, portSources: DEFAULT_PORT_SOURCES }],
  create(context, [options]) {
    const { info } = getContextLayerInfo(context);
    const kinds = new Set((options.kinds ?? DEFAULT_PORT_KINDS).map(normalize));
    if (!info?.normalizedKind || !kinds.has(info.normalizedKind)) return {};

    const portSources = (options.portSources ?? DEFAULT_PORT_SOURCES).map(
      (source) => new RegExp(source),
    );
    const importSources = new Map<string, string>();

    return {
      ImportDeclaration(node) {
        for (const specifier of node.specifiers)
          importSources.set(specifier.local.name, node.source.value);
      },
      ClassDeclaration(node) {
        if (node.abstract || node.declare) return;
        const name = node.id?.name ?? "This class";

        if (node.implements.length === 0) {
          context.report({ node: node.id ?? node, messageId: "missingPort", data: { name } });
          return;
        }

        const isPort = node.implements.some((clause) => {
          const identifier = rootIdentifier(clause.expression);
          const source = identifier === undefined ? undefined : importSources.get(identifier);
          return source !== undefined && portSources.some((pattern) => pattern.test(source));
        });
        if (isPort) return;

        context.report({
          node: node.id ?? node,
          messageId: "notAPort",
          data: {
            name,
            interfaces: node.implements
              .map((clause) => context.sourceCode.getText(clause))
              .join(", "),
          },
        });
      },
    };
  },
});
