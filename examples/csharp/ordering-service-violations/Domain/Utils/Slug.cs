// expect: DDD002
// Domain/ has no Utils/ folder: helpers belong to a model, a contract or a value object.
namespace Ordering.Domain.Utils;

public static class Slug
{
    public static string From(string value) => value.Trim().ToLowerInvariant().Replace(' ', '-');
}
