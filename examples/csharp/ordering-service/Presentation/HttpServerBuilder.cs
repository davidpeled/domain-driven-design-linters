using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Ordering.Presentation.Controllers;
using Ordering.Presentation.Endpoints;
using Ordering.Presentation.Middlewares;

namespace Ordering.Presentation;

public static class HttpServerBuilder
{
    public static WebApplication Build(WebApplicationBuilder builder, OrderController controller, int port)
    {
        builder.WebHost.UseUrls($"http://localhost:{port}");
        // Serialization is a transport concern: the domain's enums stay free of JSON attributes.
        builder.Services.ConfigureHttpJsonOptions(json => json.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        var app = builder.Build();
        app.UseMiddleware<ErrorHandlerMiddleware>();
        app.MapOrders(controller);
        return app;
    }
}
