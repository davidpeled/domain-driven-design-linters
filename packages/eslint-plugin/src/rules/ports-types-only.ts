import { AST_NODE_TYPES, type TSESTree } from "@typescript-eslint/utils";
import { createRule } from "../utils/create-rule.js";
import { getContextLayerInfo, normalize } from "../utils/layers.js";

type Options = [{ allowTypeGuards?: boolean; portFolders?: string[]; portKinds?: string[] }];

const TYPE_ONLY = new Set<AST_NODE_TYPES>([
  AST_NODE_TYPES.ImportDeclaration,
  AST_NODE_TYPES.TSImportEqualsDeclaration,
  AST_NODE_TYPES.TSInterfaceDeclaration,
  AST_NODE_TYPES.TSTypeAliasDeclaration,
  AST_NODE_TYPES.TSDeclareFunction,
  AST_NODE_TYPES.ExportAllDeclaration,
]);

function isTypeGuard(node: TSESTree.Node): boolean {
  return (
    node.type === AST_NODE_TYPES.FunctionDeclaration &&
    node.returnType?.typeAnnotation.type === AST_NODE_TYPES.TSTypePredicate
  );
}

function isDeclared(node: TSESTree.Node): boolean {
  return "declare" in node && node.declare === true;
}

export const portsTypesOnly = createRule<Options, "runtimeCode">({
  name: "ports-types-only",
  meta: {
    type: "suggestion",
    docs: {
      description:
        "Require port files (`interfaces/` folders and `*.interface.ts`) to hold types only",
      recommended: true,
    },
    messages: {
      runtimeCode:
        "Ports hold types only. Move this runtime code out of the interface file: an implementation belongs in an adapter, a value in a contract or constants file.",
    },
    defaultOptions: [
      { allowTypeGuards: true, portFolders: ["interfaces"], portKinds: ["interface"] },
    ],
    schema: [
      {
        type: "object",
        properties: {
          allowTypeGuards: {
            type: "boolean",
            description: "Allow functions whose return type is a type predicate (`value is T`).",
          },
          portFolders: {
            type: "array",
            items: { type: "string" },
            description: "Folder names inside a layer whose files are ports.",
          },
          portKinds: {
            type: "array",
            items: { type: "string" },
            description: "File kinds that are ports wherever they live in a layer.",
          },
        },
        additionalProperties: false,
      },
    ],
  },
  defaultOptions: [
    { allowTypeGuards: true, portFolders: ["interfaces"], portKinds: ["interface"] },
  ],
  create(context, [options]) {
    const { info } = getContextLayerInfo(context);
    if (!info) return {};

    const portFolders = new Set((options.portFolders ?? ["interfaces"]).map(normalize));
    const portKinds = new Set((options.portKinds ?? ["interface"]).map(normalize));
    const isPortFile =
      info.folders.some((folder) => portFolders.has(normalize(folder))) ||
      (info.normalizedKind !== undefined && portKinds.has(info.normalizedKind));
    if (!isPortFile) return {};

    const allowTypeGuards = options.allowTypeGuards ?? true;
    const isAllowed = (node: TSESTree.Node): boolean =>
      TYPE_ONLY.has(node.type) || isDeclared(node) || (allowTypeGuards && isTypeGuard(node));

    return {
      Program(program) {
        for (const statement of program.body) {
          let target: TSESTree.Node = statement;
          if (statement.type === AST_NODE_TYPES.ExportNamedDeclaration) {
            if (!statement.declaration) continue; // `export { a } from "..."` / `export type { A }`
            target = statement.declaration;
          } else if (statement.type === AST_NODE_TYPES.ExportDefaultDeclaration) {
            target = statement.declaration;
          }
          if (!isAllowed(target)) context.report({ node: target, messageId: "runtimeCode" });
        }
      },
    };
  },
});
