import type { TSESLint } from "@typescript-eslint/utils";
import type { DddRuleDocs } from "../utils/create-rule.js";
import { allowedLayerSubfolders } from "./allowed-layer-subfolders.js";
import { dependOnPorts } from "./depend-on-ports.js";
import { fileInCorrectLayer } from "./file-in-correct-layer.js";
import { layerImports } from "./layer-imports.js";
import { noFrameworkInDomain } from "./no-framework-in-domain.js";
import { noLayerBarrels } from "./no-layer-barrels.js";
import { portsTypesOnly } from "./ports-types-only.js";
import { serviceImplementsPort } from "./service-implements-port.js";
// new-rule: imports

/**
 * Registry of every rule in the plugin, keyed by rule name.
 *
 * Add new rules with `npm run new-rule <rule-name>`, which creates the rule,
 * its test and its doc, and registers it here.
 */
export type DddRule = TSESLint.RuleModule<string, readonly unknown[], DddRuleDocs>;

export const rules: Record<string, DddRule> = {
  "allowed-layer-subfolders": allowedLayerSubfolders,
  "depend-on-ports": dependOnPorts,
  "file-in-correct-layer": fileInCorrectLayer,
  "layer-imports": layerImports,
  "no-framework-in-domain": noFrameworkInDomain,
  "no-layer-barrels": noLayerBarrels,
  "ports-types-only": portsTypesOnly,
  "service-implements-port": serviceImplementsPort,
  // new-rule: entries
};
