// expect: DDD004
// A serializer attribute in the domain ties the model to one wire format.
using System.Text.Json.Serialization;

namespace Ordering.Domain.Model;

public sealed record Money([property: JsonPropertyName("cents")] long Cents);
