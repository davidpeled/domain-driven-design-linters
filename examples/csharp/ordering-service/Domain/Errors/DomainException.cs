using System;

namespace Ordering.Domain.Errors;

/// <summary>Domain errors with stable codes.</summary>
public class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class OrderNotFoundException(string orderId)
    : DomainException("ORDER_NOT_FOUND", $"Order {orderId} was not found.");

public sealed class InvalidOrderException(string message) : DomainException("INVALID_ORDER", message);
