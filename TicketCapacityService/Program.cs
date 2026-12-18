
using Microsoft.AspNetCore.Server.Kestrel.Core;
using TicketCapacityService.Services;
using TicketCapacityService.Data;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(8080, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

builder.Services.AddGrpc();

var app = builder.Build();

ResourceStore.Reset();

app.MapGrpcService<TicketCapacityGrpcService>();
app.MapGet("/", () => "Ticket Capacity gRPC Service is running.");

app.Run();
