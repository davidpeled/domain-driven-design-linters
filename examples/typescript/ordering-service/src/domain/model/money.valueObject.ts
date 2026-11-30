import { InvalidOrderError } from "../errors/domain.error.ts";

export class Money {
  readonly cents: number;

  private constructor(cents: number) {
    this.cents = cents;
  }

  static ofCents(cents: number): Money {
    if (!Number.isInteger(cents) || cents < 0)
      throw new InvalidOrderError("Amounts are whole, non-negative cents.");
    return new Money(cents);
  }

  add(other: Money): Money {
    return new Money(this.cents + other.cents);
  }

  times(quantity: number): Money {
    return Money.ofCents(this.cents * quantity);
  }
}
