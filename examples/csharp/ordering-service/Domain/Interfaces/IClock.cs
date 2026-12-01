namespace Ordering.Domain.Interfaces;

public interface IClock
{
    /// <summary>The current instant as an ISO-8601 string.</summary>
    string Now();
}
