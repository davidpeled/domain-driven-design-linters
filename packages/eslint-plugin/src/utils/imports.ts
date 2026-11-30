import { AST_NODE_TYPES, type TSESLint, type TSESTree } from "@typescript-eslint/utils";
import path from "node:path";
import { getDddSettings } from "./settings.js";
import { getLayerFileInfo, type LayerFileInfo, type ResolvedSettings } from "./layers.js";

export interface ImportReference {
  /** The node to report on (the import source literal). */
  node: TSESTree.Node;
  /** The module specifier as written. */
  source: string;
  /** `import type`, `export type` or an import whose every specifier is `type`. */
  typeOnly: boolean;
}

function isTypeOnly(node: TSESTree.ImportDeclaration): boolean {
  if (node.importKind === "type") return true;
  return (
    node.specifiers.length > 0 &&
    node.specifiers.every(
      (specifier) =>
        specifier.type === AST_NODE_TYPES.ImportSpecifier && specifier.importKind === "type",
    )
  );
}

/** Listeners that call `onImport` for every static import, re-export and literal dynamic import. */
export function importListeners(
  onImport: (reference: ImportReference) => void,
): TSESLint.RuleListener {
  return {
    ImportDeclaration(node) {
      onImport({ node: node.source, source: node.source.value, typeOnly: isTypeOnly(node) });
    },
    ExportAllDeclaration(node) {
      onImport({
        node: node.source,
        source: node.source.value,
        typeOnly: node.exportKind === "type",
      });
    },
    ExportNamedDeclaration(node) {
      if (node.source)
        onImport({
          node: node.source,
          source: node.source.value,
          typeOnly: node.exportKind === "type",
        });
    },
    ImportExpression(node) {
      if (node.source.type === AST_NODE_TYPES.Literal && typeof node.source.value === "string") {
        onImport({ node: node.source, source: node.source.value, typeOnly: false });
      }
    },
    TSImportEqualsDeclaration(node) {
      const reference = node.moduleReference;
      if (reference.type === AST_NODE_TYPES.TSExternalModuleReference) {
        onImport({
          node: reference.expression,
          source: reference.expression.value,
          typeOnly: node.importKind === "type",
        });
      }
    },
  };
}

/** Whether a specifier points into the project (relative, absolute or a configured alias) rather than a package. */
export function isInternalSource(source: string, aliases: Record<string, string>): boolean {
  return (
    source.startsWith(".") ||
    source.startsWith("/") ||
    Object.keys(aliases).some((alias) => source.startsWith(alias))
  );
}

/** The package name of a bare specifier: `express`, `@nestjs/common`, `node:crypto`. */
export function packageName(source: string): string {
  const parts = source.split("/");
  return source.startsWith("@") ? parts.slice(0, 2).join("/") : parts[0]!;
}

/**
 * The layer file an internal import points to, or undefined for packages and files outside the layers.
 * Directory imports (`../domain/interfaces`) resolve too.
 */
export function resolveImportTarget(
  context: Readonly<TSESLint.RuleContext<string, readonly unknown[]>>,
  resolved: ResolvedSettings,
  source: string,
): LayerFileInfo | undefined {
  const aliases = getDddSettings(context).aliases ?? {};
  let absolute: string | undefined;
  if (source.startsWith(".")) {
    absolute = path.resolve(path.dirname(context.filename), source);
  } else if (source.startsWith("/")) {
    absolute = source;
  } else {
    const alias = Object.keys(aliases).find((prefix) => source.startsWith(prefix));
    if (alias === undefined) return undefined;
    absolute = path.resolve(context.cwd, aliases[alias]!, source.slice(alias.length));
  }
  return (
    getLayerFileInfo(absolute, resolved) ??
    getLayerFileInfo(path.join(absolute, "index.ts"), resolved)
  );
}
