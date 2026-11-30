import { DomainError, OrderNotFoundError } from "../../domain/errors/domain.error.ts";

export interface ErrorResponse {
  readonly status: number;
  readonly body: { readonly code: string; readonly message: string };
}

const NOT_FOUND = 404;
const UNPROCESSABLE = 422;
const INTERNAL = 500;

export function toErrorResponse(error: unknown): ErrorResponse {
  if (error instanceof OrderNotFoundError)
    return { status: NOT_FOUND, body: { code: error.code, message: error.message } };
  if (error instanceof DomainError)
    return { status: UNPROCESSABLE, body: { code: error.code, message: error.message } };
  return { status: INTERNAL, body: { code: "INTERNAL", message: "Something went wrong." } };
}
