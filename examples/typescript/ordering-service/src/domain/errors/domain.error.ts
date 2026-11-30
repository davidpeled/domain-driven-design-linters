export abstract class DomainError extends Error {
  abstract readonly code: string;

  protected constructor(message: string) {
    super(message);
    this.name = new.target.name;
  }
}

export class OrderNotFoundError extends DomainError {
  readonly code = "ORDER_NOT_FOUND";

  constructor(orderId: string) {
    super(`Order ${orderId} was not found.`);
  }
}

export class InvalidOrderError extends DomainError {
  readonly code = "INVALID_ORDER";

  constructor(reason: string) {
    super(reason);
  }
}
