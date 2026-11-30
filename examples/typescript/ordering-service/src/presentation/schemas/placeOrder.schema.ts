import type { OrderLine, PlaceOrderRequest } from "../../domain/contracts/order.contract.ts";
import { InvalidOrderError } from "../../domain/errors/domain.error.ts";

const isRecord = (value: unknown): value is Record<string, unknown> =>
  typeof value === "object" && value !== null;

function parseLine(value: unknown): OrderLine {
  if (!isRecord(value)) throw new InvalidOrderError("Each line must be an object.");
  const { sku, quantity, unitPriceCents } = value;
  if (
    typeof sku !== "string" ||
    typeof quantity !== "number" ||
    typeof unitPriceCents !== "number"
  ) {
    throw new InvalidOrderError(
      "A line needs sku (string), quantity and unitPriceCents (numbers).",
    );
  }
  return { sku, quantity, unitPriceCents };
}

/** Validates an untrusted request body. */
export function parsePlaceOrderRequest(body: unknown): PlaceOrderRequest {
  if (!isRecord(body) || typeof body["customerId"] !== "string" || !Array.isArray(body["lines"])) {
    throw new InvalidOrderError("Expected { customerId: string, lines: [...] }.");
  }
  return { customerId: body["customerId"], lines: body["lines"].map(parseLine) };
}
