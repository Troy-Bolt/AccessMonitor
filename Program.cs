using System.Collections.Concurrent;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var adminUser = Environment.GetEnvironmentVariable("ACCESSMONITOR_ADMIN_USER");
var adminPass = Environment.GetEnvironmentVariable("ACCESSMONITOR_ADMIN_PASS");

var events = new ConcurrentQueue<SensitiveEvent>();

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/admin"))
    {
        if (string.IsNullOrWhiteSpace(adminUser) || string.IsNullOrWhiteSpace(adminPass))
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsync("Admin credentials not configured");
            return;
        }

        var auth = context.Request.Headers.Authorization.ToString();

        if (string.IsNullOrWhiteSpace(auth) || !auth.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.Headers.WWWAuthenticate = "Basic ";
            return;
        }

        try
        {
            var encoded = auth["Basic ".Length..].Trim();
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(encoded));

            var parts = decoded.Split(':', 2);

            if (parts.Length != 2)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            if (parts[0] != adminUser || parts[1] != adminPass)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

        }
        catch
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        await next();
        return;
    }
   await next(); 
});

app.MapGet("/", () => "AccessMonitor is Running!");

app.MapPost("/events", (CreateEventRequest req) =>
{
    if (string.IsNullOrWhiteSpace(req.Type))
    {
    return Results.BadRequest("Type is Required");
    }

    if (string.IsNullOrWhiteSpace(req.Message))
    {
    return Results.BadRequest("Message is Required");
    }

    var ev = new SensitiveEvent(
        Id: Guid.NewGuid(),
        Type: req.Type.Trim(),
        Message: req.Message.Trim(),
        CreatedAtUtc: DateTimeOffset.UtcNow
    );

    events.Enqueue(ev);
    return Results.Ok("OK");
});

Console.WriteLine(Environment.GetEnvironmentVariable("ACCESSMONITOR_ADMIN_USER"));


app.MapGet("/admin/events", () => Results.Ok(events));

app.Run();

record CreateEventRequest(string Type, string Message);
record SensitiveEvent(Guid Id, string Type, string Message, DateTimeOffset CreatedAtUtc);
