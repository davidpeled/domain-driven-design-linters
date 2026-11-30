/**
 * Benchmarks the plugin's rules.
 *
 *   npm run bench                                   # default matrix of generated repos
 *   npm run bench -- --sizes 1000x80,5000x200       # <files>x<lines per file>
 *   npm run bench -- --path ../my-service --path .  # real repositories (all .ts/.tsx files)
 *   npm run bench -- --runs 5 --out bench-results   # more runs, write report.md + report.json
 *   npm run bench -- --budget 10                    # fail if rules take > 10 ms per 1,000 lines
 *
 * Each case runs once to warm up, then `--runs` times; the median of each number is reported.
 * "Rules" is the time spent inside this plugin's rules only; parsing is reported separately.
 */
import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { basename, join, resolve } from "node:path";
import { parseArgs } from "node:util";
import tsParser from "@typescript-eslint/parser";
import { ESLint, type Linter } from "eslint";
import plugin from "../dist/index.js";
import { generateRepo } from "./generate.ts";

const { values } = parseArgs({
  options: {
    sizes: { type: "string", default: "100x80,1000x80,5000x80,1000x400" },
    path: { type: "string", multiple: true, default: [] },
    runs: { type: "string", default: "3" },
    out: { type: "string" },
    budget: { type: "string" },
  },
});

const RULE_PREFIX = "ddd/";
const RULES = Object.keys(plugin.rules).map((name) => `${RULE_PREFIX}${name}`);
const runs = Math.max(1, Number(values.runs));

interface Measurement {
  wallMs: number;
  parseMs: number;
  rulesMs: number;
  perRuleMs: Record<string, number>;
}

interface CaseResult extends Measurement {
  name: string;
  files: number;
  lines: number;
  reports: number;
}

const median = (numbers: number[]): number => {
  const sorted = [...numbers].sort((a, b) => a - b);
  const middle = Math.floor(sorted.length / 2);
  return sorted.length % 2 ? sorted[middle]! : (sorted[middle - 1]! + sorted[middle]!) / 2;
};

async function lintOnce(
  cwd: string,
): Promise<{ measurement: Measurement; results: ESLint.LintResult[] }> {
  const eslint = new ESLint({
    cwd,
    overrideConfigFile: true,
    overrideConfig: [
      { ignores: ["**/node_modules/**", "**/dist/**", "**/coverage/**"] },
      { files: ["**/*.ts", "**/*.tsx"], languageOptions: { parser: tsParser } },
      plugin.configs.recommended as Linter.Config,
    ],
    stats: true,
    cache: false,
    errorOnUnmatchedPattern: false,
  });
  const started = performance.now();
  const results = await eslint.lintFiles(["**/*.ts", "**/*.tsx"]);
  const wallMs = performance.now() - started;

  const perRuleMs = Object.fromEntries(RULES.map((rule) => [rule, 0]));
  let parseMs = 0;
  for (const result of results) {
    for (const pass of result.stats?.times.passes ?? []) {
      parseMs += pass.parse?.total ?? 0;
      for (const [rule, time] of Object.entries(pass.rules ?? {})) {
        if (rule in perRuleMs) perRuleMs[rule]! += time.total;
      }
    }
  }
  const rulesMs = Object.values(perRuleMs).reduce((sum, time) => sum + time, 0);
  return { measurement: { wallMs, parseMs, rulesMs, perRuleMs }, results };
}

async function measure(name: string, cwd: string): Promise<CaseResult> {
  const { results } = await lintOnce(cwd); // warm-up
  const lines = results.reduce(
    (sum, result) => sum + readFileSync(result.filePath, "utf8").split("\n").length,
    0,
  );
  const reports = results.reduce((sum, result) => sum + result.messages.length, 0);

  const samples: Measurement[] = [];
  for (let run = 0; run < runs; run++) samples.push((await lintOnce(cwd)).measurement);

  return {
    name,
    files: results.length,
    lines,
    reports,
    wallMs: median(samples.map((s) => s.wallMs)),
    parseMs: median(samples.map((s) => s.parseMs)),
    rulesMs: median(samples.map((s) => s.rulesMs)),
    perRuleMs: Object.fromEntries(
      RULES.map((rule) => [rule, median(samples.map((s) => s.perRuleMs[rule]!))]),
    ),
  };
}

const cases: { name: string; cwd: string }[] = [];
for (const size of values.sizes ? values.sizes.split(",").filter(Boolean) : []) {
  const [files, lines] = size.split("x").map(Number);
  if (!files || !lines) throw new Error(`Bad size "${size}": use <files>x<lines>, e.g. 1000x80`);
  const cwd = join(tmpdir(), "ddd-lint-bench", `${files}x${lines}`);
  generateRepo(cwd, files, lines);
  cases.push({ name: `generated ${files} files x ${lines} lines`, cwd });
}
for (const path of values.path ?? [])
  cases.push({ name: basename(resolve(path)), cwd: resolve(path) });

const results: CaseResult[] = [];
for (const { name, cwd } of cases) {
  process.stderr.write(`benchmarking ${name} ...\n`);
  results.push(await measure(name, cwd));
}

const fmt = (value: number, digits = 1): string => value.toFixed(digits);
const perThousandLines = (result: CaseResult): number => (result.rulesMs / result.lines) * 1000;
const shortRule = (rule: string): string => rule.slice(RULE_PREFIX.length);

const summary = [
  "| Case | Files | Lines | Wall (ms) | Parse (ms) | Rules (ms) | Rules ms / file | Rules ms / 1k lines | Reports |",
  "| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |",
  ...results.map(
    (r) =>
      `| ${r.name} | ${r.files} | ${r.lines} | ${fmt(r.wallMs, 0)} | ${fmt(r.parseMs, 0)} | ${fmt(r.rulesMs)} | ${fmt(r.rulesMs / r.files, 3)} | ${fmt(perThousandLines(r), 3)} | ${r.reports} |`,
  ),
];
const perRule = [
  `| Case | ${RULES.map(shortRule).join(" | ")} |`,
  `| --- | ${RULES.map(() => "---:").join(" | ")} |`,
  ...results.map(
    (r) => `| ${r.name} | ${RULES.map((rule) => fmt(r.perRuleMs[rule]!, 2)).join(" | ")} |`,
  ),
];
const report = [
  `# Rule performance`,
  "",
  `Node ${process.version}, ${runs} timed run(s) per case after one warm-up, medians. Times are totals for the whole repository.`,
  "",
  ...summary,
  "",
  "## Time per rule (ms)",
  "",
  ...perRule,
  "",
].join("\n");

console.log(report);

if (values.out) {
  const out = resolve(values.out);
  mkdirSync(out, { recursive: true });
  writeFileSync(join(out, "report.md"), report);
  writeFileSync(
    join(out, "report.json"),
    JSON.stringify({ node: process.version, runs, results }, null, 2),
  );
  process.stderr.write(`wrote ${join(out, "report.md")} and report.json\n`);
}
if (process.env["GITHUB_STEP_SUMMARY"])
  writeFileSync(process.env["GITHUB_STEP_SUMMARY"], report, { flag: "a" });

if (values.budget) {
  const budget = Number(values.budget);
  const over = results.filter((r) => perThousandLines(r) > budget);
  if (over.length) {
    console.error(
      `Over budget (${budget} ms of rule time per 1,000 lines): ${over.map((r) => `${r.name} = ${fmt(perThousandLines(r), 3)}`).join(", ")}`,
    );
    process.exit(1);
  }
}
