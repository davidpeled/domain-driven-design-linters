import { readdirSync } from "node:fs";
import { describe, expect, it } from "vitest";
import plugin, { rules } from "../src/index.js";

const ruleNames = Object.keys(rules);
const docsDir = new URL("../../../docs/eslint-plugin/rules/", import.meta.url);
const testsDir = new URL("./rules/", import.meta.url);

describe("plugin", () => {
  it("exposes name and version metadata", () => {
    expect(plugin.meta.name).toBe("eslint-plugin-domain-driven-design");
    expect(plugin.meta.version).toEqual(expect.any(String));
  });

  it("exposes a recommended flat config that registers the plugin", () => {
    expect(plugin.configs.recommended.plugins).toEqual({ ddd: plugin });
  });

  it("only enables known rules in the recommended config", () => {
    for (const key of Object.keys(plugin.configs.recommended.rules ?? {})) {
      expect(ruleNames).toContain(key.replace(/^ddd\//, ""));
    }
  });
});

describe.runIf(ruleNames.length > 0)("every rule", () => {
  const docs = readdirSync(docsDir).filter((f) => f.endsWith(".md"));
  const tests = readdirSync(testsDir).filter((f) => f.endsWith(".test.ts"));

  it.each(ruleNames)("%s has docs, a test, and meta", (name) => {
    expect(docs).toContain(`${name}.md`);
    expect(tests).toContain(`${name}.test.ts`);
    const rule = rules[name];
    expect(rule?.meta.docs?.description).toBeTruthy();
  });
});
