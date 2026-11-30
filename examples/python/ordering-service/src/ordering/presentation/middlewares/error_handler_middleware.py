from __future__ import annotations

from dataclasses import dataclass

from ordering.domain.errors.domain_error import DomainError, OrderNotFoundError

NOT_FOUND = 404
UNPROCESSABLE = 422
INTERNAL = 500


@dataclass(frozen=True)
class ErrorResponse:
    status: int
    body: dict[str, str]


def to_error_response(error: Exception) -> ErrorResponse:
    if isinstance(error, OrderNotFoundError):
        return ErrorResponse(NOT_FOUND, {"code": error.code, "message": str(error)})
    if isinstance(error, DomainError):
        return ErrorResponse(UNPROCESSABLE, {"code": error.code, "message": str(error)})
    return ErrorResponse(INTERNAL, {"code": "INTERNAL", "message": "Something went wrong."})
