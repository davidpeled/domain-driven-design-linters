// expect: ddd/no-framework-in-domain
// The domain is framework-free: no packages or Node built-ins.
import { randomUUID } from "node:crypto";

export const moneyId = (): string => randomUUID();
