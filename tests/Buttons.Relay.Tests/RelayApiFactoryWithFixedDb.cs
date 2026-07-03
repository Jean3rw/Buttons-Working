using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Buttons.Relay.Tests;

/// <summary>
/// Like <see cref="RelayApiFactory"/> but points at a caller-supplied db path
/// and never deletes it -- lets a test spin up a second "process" against the
/// same file to prove data survives a restart.
/// </summary>
public sealed class RelayApiFactoryWithFixedDb : WebApplicationFactory<Program>
{
    private readonly string _dbPath;

    public RelayApiFactoryWithFixedDb(string dbPath)
    {
        _dbPath = dbPath;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Relay"] = $"Data Source={_dbPath}",
            });
        });
    }
}
