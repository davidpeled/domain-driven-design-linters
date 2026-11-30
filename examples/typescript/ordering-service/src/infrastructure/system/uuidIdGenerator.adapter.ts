import { randomUUID } from "node:crypto";
import type { IIdGenerator } from "../../domain/interfaces/idGenerator.interface.ts";

export class UuidIdGeneratorAdapter implements IIdGenerator {
  next(): string {
    return randomUUID();
  }
}
