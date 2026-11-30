// expect: ddd/ports-types-only
// A port file holds types only; this constant exists at runtime.
export const DEFAULT_PAGE_SIZE = 20;

export interface IOrderRepository {
  findById(orderId: string): Promise<unknown>;
}
