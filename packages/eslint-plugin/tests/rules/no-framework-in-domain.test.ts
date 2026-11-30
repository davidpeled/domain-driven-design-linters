import { noFrameworkInDomain } from "../../src/rules/no-framework-in-domain.js";
import { createRuleTester } from "../setup-rule-tester.js";

const ruleTester = createRuleTester();
const domainFile = "src/domain/model/order.entity.ts";

ruleTester.run("no-framework-in-domain", noFrameworkInDomain, {
  valid: [
    {
      filename: domainFile,
      code: 'import { Money } from "./money.valueObject.js";\nimport type { X } from "../contracts/x.contract.js";',
    },
    // Other layers may use packages.
    { filename: "src/infrastructure/pg.repository.ts", code: 'import pg from "pg";' },
    { filename: "src/presentation/user.controller.ts", code: 'import express from "express";' },
    // Allow-lists.
    { filename: domainFile, code: 'import { z } from "zod";', options: [{ allow: ["zod"] }] },
    {
      filename: domainFile,
      code: 'import { Kernel } from "@acme/shared-kernel/money";',
      options: [{ allow: ["@acme/*"] }],
    },
    {
      filename: domainFile,
      code: 'import { randomUUID } from "node:crypto";',
      options: [{ allowNodeBuiltins: true }],
    },
    {
      filename: domainFile,
      code: 'import type { Request } from "express";',
      options: [{ allowTypeImports: true }],
    },
    // Aliases are internal, not packages.
    {
      filename: domainFile,
      code: 'import { Money } from "@/domain/money.valueObject.js";',
      settings: { ddd: { aliases: { "@/": "src/" } } },
    },
    // Tests are not checked.
    { filename: "src/domain/order.entity.spec.ts", code: 'import { it } from "vitest";' },
  ],
  invalid: [
    {
      filename: domainFile,
      code: 'import express from "express";',
      errors: [{ messageId: "package", data: { layer: "domain", name: "express" } }],
    },
    {
      filename: domainFile,
      code: 'import { Entity } from "typeorm";\nimport { Injectable } from "@nestjs/common/decorators";\nimport { randomUUID } from "node:crypto";\nimport type { AxiosInstance } from "axios";',
      errors: [
        { messageId: "package", data: { layer: "domain", name: "typeorm" } },
        { messageId: "package", data: { layer: "domain", name: "@nestjs/common" } },
        { messageId: "package", data: { layer: "domain", name: "node:crypto" } },
        { messageId: "package", data: { layer: "domain", name: "axios" } },
      ],
    },
    {
      filename: "src/application/order.service.ts",
      code: 'import express from "express";',
      options: [{ layers: ["domain", "application"] }],
      errors: [{ messageId: "package" }],
    },
  ],
});
