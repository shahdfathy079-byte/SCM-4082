
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Grpc.Core;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

using TicketCapacityService;
using BookingService.Data;
using BookingService.Models;
using BookingService.Services;
using BookingService.Soap;
using SoapCore;

var builder = WebApplication.CreateBuilder(args);

// OpenAPI
builder.Services.AddOpenApi();

// HTTP Client
builder.Services.AddHttpClient();

// gRPC Client
var ticketCapacityUrl =
    builder.Configuration["TicketCapacity:Url"]
    ?? "http://ticket-capacity:8080";

Console.WriteLine($"GRPC ADDRESS: {ticketCapacityUrl}");

builder.Services.AddGrpcClient<TicketCapacity.TicketCapacityClient>(
    options =>
    {
        options.Address = new Uri(ticketCapacityUrl);
    });

// SOAP
builder.Services.AddSoapCore();
builder.Services.AddScoped<IAvailabilitySoapService, AvailabilitySoapService>();

// WebSocket Notifications
builder.Services.AddSingleton<BookingNotificationService>();

// JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"];

if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException("JWT signing key is missing.");
}

var signingKey = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(jwtKey)
);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "SCM-4082",

            ValidateAudience = true,
            ValidAudience = "SCM-4082-Clients",

            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            IssuerSigningKey = signingKey,

            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            // Allow JWT through query string for WebSocket handshake
            OnMessageReceived = context =>
            {
                var accessToken =
                    context.Request.Query["access_token"];

                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) &&
                    path.StartsWithSegments("/ws"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            },

            OnAuthenticationFailed = context =>
            {
                Console.WriteLine(
                    $"JWT AUTH ERROR: {context.Exception.GetType().Name}: {context.Exception.Message}"
                );

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// SOAP Endpoint
((Microsoft.AspNetCore.Builder.IApplicationBuilder)app)
    .UseSoapEndpoint<IAvailabilitySoapService>(
        "/AvailabilityService.asmx",
        new SoapEncoderOptions(),
        SoapSerializer.DataContractSerializer
    );

// Middleware
app.UseWebSockets();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();


// ==========================================
// WEBSOCKET ENDPOINT
// ==========================================

app.MapGet("/ws", async (
    HttpContext context,
    BookingNotificationService notifications,
    TicketCapacity.TicketCapacityClient client) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    using var socket =
        await context.WebSockets.AcceptWebSocketAsync();

    var clientId = Guid.NewGuid();

    notifications.AddClient(clientId, socket);

    try
    {
        while (socket.State == WebSocketState.Open)
        {
            using var messageStream = new MemoryStream();

            var buffer = new byte[4096];
            WebSocketReceiveResult result;

            do
            {
                result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    CancellationToken.None
                );

                if (result.MessageType == WebSocketMessageType.Close)
                    break;

                if (result.MessageType != WebSocketMessageType.Text)
                    continue;

                messageStream.Write(buffer, 0, result.Count);

            } while (!result.EndOfMessage);

            if (result.MessageType == WebSocketMessageType.Close)
                break;

            try
            {
                using var document = JsonDocument.Parse(
                    messageStream.ToArray()
                );

                var root = document.RootElement;

                if (!root.TryGetProperty("action", out var actionElement) ||
                    !root.TryGetProperty("resourceId", out var resourceElement))
                {
                    await notifications.SendToClientAsync(
                        clientId,
                        JsonSerializer.Serialize(new
                        {
                            Type = "SubscriptionError",
                            Message = "Action and resourceId are required."
                        })
                    );

                    continue;
                }

                var action = actionElement.GetString();
                var resourceId = resourceElement.GetString();

                if (!string.Equals(
                    action,
                    "subscribe",
                    StringComparison.OrdinalIgnoreCase))
                {
                    await notifications.SendToClientAsync(
                        clientId,
                        JsonSerializer.Serialize(new
                        {
                            Type = "SubscriptionError",
                            Message = "Unsupported action."
                        })
                    );

                    continue;
                }

                if (string.IsNullOrWhiteSpace(resourceId))
                {
                    await notifications.SendToClientAsync(
                        clientId,
                        JsonSerializer.Serialize(new
                        {
                            Type = "SubscriptionError",
                            Message = "ResourceId cannot be empty."
                        })
                    );

                    continue;
                }

                // Validate resource through TicketCapacity gRPC service
                try
                {
                    await client.GetAvailabilityAsync(
                        new AvailabilityRequest
                        {
                            ResourceId = resourceId
                        }
                    );
                }
                catch (RpcException ex)
                {
                    await notifications.SendToClientAsync(
                        clientId,
                        JsonSerializer.Serialize(new
                        {
                            Type = "SubscriptionError",
                            ResourceId = resourceId,
                            Message = ex.StatusCode == StatusCode.NotFound
                                ? "Resource not found."
                                : "Unable to validate resource."
                        })
                    );

                    continue;
                }

                notifications.Subscribe(clientId, resourceId);

                await notifications.SendToClientAsync(
                    clientId,
                    JsonSerializer.Serialize(new
                    {
                        Type = "SubscriptionAcknowledged",
                        ResourceId = resourceId,
                        Message = "Subscribed successfully."
                    })
                );
            }
            catch (JsonException)
            {
                await notifications.SendToClientAsync(
                    clientId,
                    JsonSerializer.Serialize(new
                    {
                        Type = "SubscriptionError",
                        Message = "Invalid JSON message."
                    })
                );
            }
        }
    }
    finally
    {
        notifications.RemoveClient(clientId);

        if (socket.State == WebSocketState.Open ||
            socket.State == WebSocketState.CloseReceived)
        {
            await socket.CloseAsync(
                WebSocketCloseStatus.NormalClosure,
                "Connection closed",
                CancellationToken.None
            );
        }
    }
}).RequireAuthorization();


// ==========================================
// JWT LOGIN ENDPOINT
// ==========================================

app.MapPost("/api/auth/token", (LoginRequest request) =>
{
    string role;

    if (request.Username == "admin" &&
        request.Password == "Admin@4082")
    {
        role = "Admin";
    }
    else if (request.Username == "user" &&
             request.Password == "User@4082")
    {
        role = "User";
    }
    else
    {
        return Results.Unauthorized();
    }

    var claims = new[]
    {
        new Claim(ClaimTypes.Name, request.Username),
        new Claim(ClaimTypes.Role, role)
    };

    var credentials = new SigningCredentials(
        signingKey,
        SecurityAlgorithms.HmacSha256
    );

    var token = new JwtSecurityToken(
        issuer: "SCM-4082",
        audience: "SCM-4082-Clients",
        claims: claims,
        expires: DateTime.UtcNow.AddHours(2),
        signingCredentials: credentials
    );

    return Results.Ok(new
    {
        token = new JwtSecurityTokenHandler().WriteToken(token),
        role
    });
});


// ==========================================
// GET ALL BOOKINGS
// Any authenticated user
// ==========================================

app.MapGet("/api/bookings", () =>
{
    lock (BookingStore.LockObject)
    {
        return Results.Ok(BookingStore.Bookings.Values);
    }
}).RequireAuthorization();


// ==========================================
// CREATE BOOKING
// Any authenticated user
// ==========================================

app.MapPost("/api/bookings", async (
    CreateBookingRequest request,
    TicketCapacity.TicketCapacityClient client,
    BookingNotificationService notifications) =>
{
    if (string.IsNullOrWhiteSpace(request.ResourceId) ||
        string.IsNullOrWhiteSpace(request.CustomerName) ||
        request.Seats < 1 ||
        request.Seats > 3)
    {
        return Results.BadRequest(
            "Invalid booking data. Seats must be between 1 and 3."
        );
    }

    var transactionId = Guid.NewGuid().ToString();

    var grpcResponse = await client.ReserveSeatsAsync(
        new ReserveSeatsRequest
        {
            TransactionId = transactionId,
            ResourceId = request.ResourceId,
            Seats = request.Seats
        }
    );

    if (!grpcResponse.Success)
        return Results.BadRequest(grpcResponse.Message);

    var booking = new Booking
    {
        TransactionId = transactionId,
        ResourceId = request.ResourceId,
        Seats = request.Seats,
        CustomerName = request.CustomerName
    };

    lock (BookingStore.LockObject)
    {
        BookingStore.Bookings.Add(transactionId, booking);
    }

    var availability = await client.GetAvailabilityAsync(
        new AvailabilityRequest
        {
            ResourceId = booking.ResourceId
        }
    );

    await notifications.BroadcastAsync(
        booking.ResourceId,
        JsonSerializer.Serialize(new
        {
            TransactionId = booking.TransactionId,
            ResourceId = booking.ResourceId,
            EventType = "BookingCreated",
            RemainingCapacity = availability.AvailableSeats
        })
    );

    return Results.Created(
        $"/api/bookings/{transactionId}",
        booking
    );

}).RequireAuthorization();


// ==========================================
// UPDATE BOOKING
// Admin only
// ==========================================

app.MapPut("/api/bookings/{transactionId}", async (
    string transactionId,
    UpdateBookingRequest request,
    TicketCapacity.TicketCapacityClient client,
    BookingNotificationService notifications) =>
{
    if (request.Seats < 1 || request.Seats > 3)
        return Results.BadRequest("Seats must be between 1 and 3.");

    Booking? booking;

    lock (BookingStore.LockObject)
    {
        if (!BookingStore.Bookings.TryGetValue(
            transactionId,
            out booking))
        {
            return Results.NotFound("Booking not found.");
        }
    }

    var grpcResponse = await client.AdjustReservationAsync(
        new AdjustReservationRequest
        {
            TransactionId = transactionId,
            ResourceId = booking.ResourceId,
            NewSeats = request.Seats
        }
    );

    if (!grpcResponse.Success)
        return Results.BadRequest(grpcResponse.Message);

    lock (BookingStore.LockObject)
    {
        booking.Seats = request.Seats;
    }

    var availability = await client.GetAvailabilityAsync(
        new AvailabilityRequest
        {
            ResourceId = booking.ResourceId
        }
    );

    await notifications.BroadcastAsync(
        booking.ResourceId,
        JsonSerializer.Serialize(new
        {
            TransactionId = booking.TransactionId,
            ResourceId = booking.ResourceId,
            EventType = "BookingUpdated",
            RemainingCapacity = availability.AvailableSeats
        })
    );

    return Results.Ok(booking);

}).RequireAuthorization(
    policy => policy.RequireRole("Admin")
);


// ==========================================
// CANCEL BOOKING
// Admin only
// ==========================================

app.MapDelete("/api/bookings/{transactionId}", async (
    string transactionId,
    TicketCapacity.TicketCapacityClient client,
    BookingNotificationService notifications) =>
{
    Booking? booking;

    lock (BookingStore.LockObject)
    {
        if (!BookingStore.Bookings.TryGetValue(
            transactionId,
            out booking))
        {
            return Results.NotFound("Booking not found.");
        }
    }

    var grpcResponse = await client.ReleaseSeatsAsync(
        new ReleaseSeatsRequest
        {
            TransactionId = transactionId,
            ResourceId = booking.ResourceId
        }
    );

    if (!grpcResponse.Success)
        return Results.BadRequest(grpcResponse.Message);

    lock (BookingStore.LockObject)
    {
        BookingStore.Bookings.Remove(transactionId);
    }

    var availability = await client.GetAvailabilityAsync(
        new AvailabilityRequest
        {
            ResourceId = booking.ResourceId
        }
    );

    await notifications.BroadcastAsync(
        booking.ResourceId,
        JsonSerializer.Serialize(new
        {
            TransactionId = booking.TransactionId,
            ResourceId = booking.ResourceId,
            EventType = "BookingCancelled",
            RemainingCapacity = availability.AvailableSeats
        })
    );

    return Results.Ok("Booking cancelled successfully.");

}).RequireAuthorization(
    policy => policy.RequireRole("Admin")
);


// ==========================================
// TEST GRPC AVAILABILITY
// ==========================================

app.MapGet("/test-grpc", async (
    TicketCapacity.TicketCapacityClient client) =>
{
    var response = await client.GetAvailabilityAsync(
        new AvailabilityRequest
        {
            ResourceId = "4082-R1"
        }
    );

    return Results.Ok(response);
});


// ==========================================
// TEST HTTP
// ==========================================

app.MapGet("/test-http", async (IHttpClientFactory factory) =>
{
    return await factory.CreateClient()
        .GetStringAsync("http://172.18.0.2:8080/");
});


// OpenAPI
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Run();
