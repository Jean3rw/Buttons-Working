using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Buttons.Relay.Tests;

/// <summary>
/// Points the app at a SQLite file unique to this factory instance so tests
/// don't interfere with each other, while still exercising the real on-disk
/// provider (not an in-memory shortcut) -- this is what lets
/// <see cref="PersistenceTests"/> prove data survives a process restart.
/// </summary>
public sealed class RelayApiFactory : WebApplicationFactory<Program>
{
    public string DbPath { get; } = Path.Combine(Path.GetTempPath(), $"buttons-relay-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Relay"] = $"Data Source={DbPath}",
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (File.Exists(DbPath))
        {
            File.Delete(DbPath);
        }
    }
}
