using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;
using Ordering.Bootstrap;
using Ordering.Presentation;

var builder = WebApplication.CreateBuilder(args);
using var logging = LoggerFactory.Create(log => log.AddConsole());
var (config, controller) = CompositionRoot.Compose(logging);
var app = HttpServerBuilder.Build(builder, controller, config.Port);
app.Logger.LogInformation("ordering service listening on http://localhost:{Port}", config.Port);
await app.RunAsync().ConfigureAwait(false);
