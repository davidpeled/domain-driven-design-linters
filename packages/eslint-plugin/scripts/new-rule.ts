/**
 * Scaffold a new rule: `npm run new-rule <rule-name>`
 *
 * Creates src/rules/<name>.ts, tests/rules/<name>.test.ts,
 * <repo>/docs/eslint-plugin/rules/<name>.md
 * and registers the rule in src/rules/index.ts.
 */
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { fileURLToPath } from "node:url";

const name = process.argv[2];
if (!name || !/^[a-z][a-z0-9]*(-[a-z0-9]+)*$/.test(name)) {
  console.error("Usage: npm run new-rule <kebab-case-rule-name>");
  process.exit(1);
}

const root = fileURLToPath(new URL("..", import.meta.url));
const camel = name.replace(/-([a-z0-9])/g, (_, c: string) => c.toUpperCase());

const files: Record<string, string> = {
  [`src/rules/${name}.ts`]: `import { createRule } from "../utils/create-rule.js";

type Options = [];
type MessageIds = "violation";

export const ${camel} = createRule<Options, MessageIds>({
  name: "${name}",
  meta: {
    type: "problem",
    docs: {
      description: "TODO: describe what ${name} enforces",
      recommended: false,
    },
    messages: {
      violation: "TODO: explain the violation",
    },
    schema: [],
  },
  defaultOptions: [],
  create(_context) {
    return {
      // TODO: add AST selectors, e.g. ImportDeclaration(node) { ... }
    };
  },
});
`,
  [`tests/rules/${name}.test.ts`]: `import { ${camel} } from "../../src/rules/${name}.js";
import { createRuleTester } from "../setup-rule-tester.js";

const ruleTester = createRuleTester();

ruleTester.run("${name}", ${camel}, {
  valid: [
    // TODO: code that must NOT be reported
    "const ok = 1;",
  ],
  invalid: [
    // TODO: code that MUST be reported, e.g.
    // { code: "...", errors: [{ messageId: "violation" }] },
  ],
});
`,
  [`../../docs/eslint-plugin/rules/${name}.md`]: `# ddd/${name}

TODO: one-line summary.

## Rule details

TODO: explain the DDD principle this rule protects.

Examples of **incorrect** code:

\`\`\`ts
// TODO
\`\`\`

Examples of **correct** code:

\`\`\`ts
// TODO
\`\`\`

## Options

This rule has no options.
`,
};

for (const [rel, content] of Object.entries(files)) {
  const path = `${root}${rel}`;
  if (existsSync(path)) {
    console.error(`Refusing to overwrite ${rel}`);
    process.exit(1);
  }
  writeFileSync(path, content);
  console.log(`created ${rel}`);
}

const indexPath = `${root}src/rules/index.ts`;
const index = readFileSync(indexPath, "utf8")
  .replace("// new-rule: imports", `import { ${camel} } from "./${name}.js";\n// new-rule: imports`)
  .replace("// new-rule: entries", `"${name}": ${camel},\n  // new-rule: entries`);
writeFileSync(indexPath, index);
console.log("registered in src/rules/index.ts");
