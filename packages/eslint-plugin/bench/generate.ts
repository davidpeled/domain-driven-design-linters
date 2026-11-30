/**
 * Generates a synthetic DDD repository with a given number of files and lines per file.
 * Each module (bounded context) gets one file per layer, so every rule has work to do.
 */
import { mkdirSync, rmSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";

interface Template {
  path: (name: string) => string;
  head: (name: string, Name: string) => string;
  member: (index: number) => string;
  tail: string;
}

const pascal = (value: string): string => value.charAt(0).toUpperCase() + value.slice(1);

const TEMPLATES: Template[] = [
  {
    path: (n) => `domain/interfaces/${n}Repository.interface.ts`,
    head: (n, N) =>
      `import type { ${N} } from "../contracts/${n}.contract.js";\n\nexport interface I${N}Repository {\n`,
    member: (i) =>
      `  /** Finds record ${i}. */\n  find${i}(id: string): Promise<${"unknown"} | null>;\n`,
    tail: "}\n",
  },
  {
    path: (n) => `domain/contracts/${n}.contract.ts`,
    head: (_n, N) =>
      `export const ${N}Status = { Active: "active", Closed: "closed" } as const;\n\nexport interface ${N} {\n  id: string;\n`,
    member: (i) => `  /** Field ${i}. */\n  field${i}: string;\n`,
    tail: "}\n",
  },
  {
    path: (n) => `application/services/${n}.service.ts`,
    head: (n, N) =>
      `import type { I${N}Repository } from "../../domain/interfaces/${n}Repository.interface.js";\nimport type { I${N}Service } from "../interfaces/${n}Service.interface.js";\n\nexport class ${N}Service implements I${N}Service {\n  constructor(private readonly repository: I${N}Repository) {}\n`,
    member: (i) =>
      `\n  async action${i}(id: string): Promise<boolean> {\n    const found = await this.repository.find${i}(id);\n    return found !== null;\n  }\n`,
    tail: "}\n",
  },
  {
    path: (n) => `infrastructure/persistence/postgres/postgres${pascal(n)}.repository.ts`,
    head: (n, N) =>
      `import type { I${N}Repository } from "../../../domain/interfaces/${n}Repository.interface.js";\n\nexport class Postgres${N}Repository implements I${N}Repository {\n  constructor(private readonly rows: Map<string, unknown>) {}\n`,
    member: (i) =>
      `\n  async find${i}(id: string): Promise<unknown | null> {\n    const row = this.rows.get(\`${i}:\${id}\`);\n    return row ?? null;\n  }\n`,
    tail: "}\n",
  },
  {
    path: (n) => `presentation/controllers/${n}.controller.ts`,
    head: (n, N) =>
      `import type { I${N}Service } from "../../application/interfaces/${n}Service.interface.js";\n\nexport class ${N}Controller {\n  constructor(private readonly service: I${N}Service) {}\n`,
    member: (i) =>
      `\n  async handle${i}(request: { params: { id: string } }): Promise<number> {\n    const ok = await this.service.action${i}(request.params.id);\n    return ok ? 200 : 404;\n  }\n`,
    tail: "}\n",
  },
];

function renderFile(template: Template, name: string, targetLines: number): string {
  let content = template.head(name, pascal(name));
  let index = 0;
  while (content.split("\n").length + template.tail.split("\n").length - 1 < targetLines) {
    content += template.member(index++);
  }
  return content + template.tail;
}

/** Writes `fileCount` files of about `linesPerFile` lines under `<root>/modules/<context>/src`. */
export function generateRepo(root: string, fileCount: number, linesPerFile: number): void {
  rmSync(root, { recursive: true, force: true });
  for (let file = 0; file < fileCount; file++) {
    const template = TEMPLATES[file % TEMPLATES.length]!;
    const entity = `entity${Math.floor(file / TEMPLATES.length)}`;
    const context = `context${Math.floor(file / (TEMPLATES.length * 20))}`;
    const path = join(root, "modules", context, "src", template.path(entity));
    mkdirSync(dirname(path), { recursive: true });
    writeFileSync(path, renderFile(template, entity, linesPerFile));
  }
}
