import type { OrderController } from "../controllers/order.controller.ts";

export interface Route {
  readonly method: "GET" | "POST";
  readonly pattern: RegExp;
  readonly handle: (match: RegExpMatchArray, body: unknown) => Promise<unknown>;
}

export function orderRoutes(controller: OrderController): Route[] {
  return [
    { method: "POST", pattern: /^\/orders$/, handle: (_match, body) => controller.place(body) },
    { method: "GET", pattern: /^\/orders\/([^/]+)$/, handle: (match) => controller.get(match[1]!) },
    {
      method: "POST",
      pattern: /^\/orders\/([^/]+)\/cancel$/,
      handle: (match) => controller.cancel(match[1]!),
    },
  ];
}
