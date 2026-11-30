import type { IClock } from "../../domain/interfaces/clock.interface.ts";

export class SystemClockAdapter implements IClock {
  now(): string {
    return new Date().toISOString();
  }
}
