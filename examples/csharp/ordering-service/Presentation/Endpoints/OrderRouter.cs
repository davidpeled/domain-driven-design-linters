using System.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Ordering.Presentation.Controllers;
using Ordering.Presentation.Schemas;

namespace Ordering.Presentation.Endpoints;

/// <summary>The route table.</summary>
public static class OrderRouter
{
    public static IEndpointRouteBuilder MapOrders(this IEndpointRouteBuilder routes, OrderController controller)
    {
        routes.MapPost("/orders", (PlaceOrderBody? body, CancellationToken ct) => controller.PlaceAsync(body, ct));
        routes.MapGet("/orders/{id}", (string id, CancellationToken ct) => controller.GetAsync(id, ct));
        routes.MapPost("/orders/{id}/cancel", (string id, CancellationToken ct) => controller.CancelAsync(id, ct));
        return routes;
    }
}
