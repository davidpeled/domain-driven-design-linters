import type { PlaceOrderRequest } from "../../domain/contracts/order.contract.ts";
import { InvalidOrderError } from "../../domain/errors/domain.error.ts";

export const MAX_LINES_PER_ORDER = 50;

export function assertOrderSize(request: PlaceOrderRequest): void {
  if (request.lines.length > MAX_LINES_PER_ORDER) {
    throw new InvalidOrderError(`An order can have at most ${MAX_LINES_PER_ORDER} lines.`);
  }
}
