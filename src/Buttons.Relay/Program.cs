using Buttons.Relay.Data;
using Buttons.Relay.Endpoints;
using Buttons.Relay.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Local SQLite file by default. For production, point ConnectionStrings:Relay
// at your Turso database instead (see README) -- the schema is plain SQLite
// either way, so no code changes are needed, only the connection string.
var connectionString = builder.Configuration.GetConnectionString("Relay")
    ?? "Data Source=relay.db";

builder.Services.AddDbContext<RelayDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddSingleton<IPushNotifier, NoOpPushNotifier>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RelayDbContext>();
    db.Database.EnsureCreated();
}

app.MapGet("/", () => "Buttons relay is running.");
app.MapPairingEndpoints();
app.MapMessageEndpoints();

app.Run();

public partial class Program;
