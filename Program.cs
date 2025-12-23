using System.Collections.Concurrent;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var adminUser = Environment.GetEnvironmentVariable("ACCESSMONITOR_ADMIN_USER");
var adminPass = Environment.GetEnvironmentVariable("ACCESSMONITOR_ADMIN_PASS");

var events = new ConcurrentQueue<SensitiveEvent>();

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
