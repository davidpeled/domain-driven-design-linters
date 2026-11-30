import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import tsParser from "@typescript-eslint/parser";
import { ESLint, type Linter } from "eslint";
import { describe, expect, it } from "vitest";
import plugin from "../src/index.js";

const examples = fileURLToPath(new URL("../../../examples/typescript/", import.meta.url));

function createLinter(): ESLint {
  return new ESLint({
    cwd: examples,
    overrideConfigFile: true,
    overrideConfig: [
      { files: ["**/*.ts"], languageOptions: { parser: tsParser } },
      plugin.configs.recommended as Linter.Config,
    ],
  });
}

const expectedRules = (filePath: string): string[] =>
  [...readFileSync(filePath, "utf8").matchAll(/^\/\/ expect: (.+)$/gm)]
    .flatMap((match) => match[1]!.split(/,\s*/))
    .sort();

describe("example ordering service", () => {
  it("passes every rule", async () => {
    const results = await createLinter().lintFiles(["ordering-service/src/**/*.ts"]);
    expect(results.length).toBeGreaterThan(15);
    const problems = results.flatMap((result) =>
      result.messages.map(
        (message) => `${result.filePath}: ${message.ruleId ?? "parse"} ${message.message}`,
      ),
    );
    expect(problems).toEqual([]);
  });
});

describe("example violations", async () => {
  const results = await createLinter().lintFiles(["ordering-service-violations/src/**/*.ts"]);

  it("covers every rule of the plugin", () => {
    const covered = new Set(results.flatMap((result) => expectedRules(result.filePath)));
    expect([...covered].sort()).toEqual(
      Object.keys(plugin.rules)
        .map((name) => `ddd/${name}`)
        .sort(),
    );
  });

  it.each(results.map((result) => [result.filePath.slice(examples.length), result] as const))(
    "%s reports exactly its expected rules",
    (_name, result) => {
      const expected = expectedRules(result.filePath);
      expect(expected.length).toBeGreaterThan(0);
      expect(
        [...new Set(result.messages.map((message) => message.ruleId ?? "parse"))].sort(),
      ).toEqual(expected);
    },
  );
});
