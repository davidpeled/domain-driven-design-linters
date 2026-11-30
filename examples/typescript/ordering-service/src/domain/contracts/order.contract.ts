export const OrderStatus = {
  Placed: "placed",
  Cancelled: "cancelled",
} as const;

export type OrderStatus = (typeof OrderStatus)[keyof typeof OrderStatus];

export interface OrderLine {
  readonly sku: string;
  readonly quantity: number;
  readonly unitPriceCents: number;
}

export interface OrderSnapshot {
  readonly id: string;
  readonly customerId: string;
  readonly lines: readonly OrderLine[];
  readonly status: OrderStatus;
  readonly placedAt: string;
}

export interface PlaceOrderRequest {
  readonly customerId: string;
  readonly lines: readonly OrderLine[];
}
