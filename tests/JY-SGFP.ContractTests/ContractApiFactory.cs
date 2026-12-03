using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace JY_SGFP.ContractTests;

public sealed class ContractApiFactory
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration(
            (_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Default"] =
                            "Host=localhost;Port=5432;" +
                            "Database=contract_test;" +
                            "Username=test;Password=test",

                        ["OpenTelemetry:Exporter"] = "None"
                    });
            });
    }
}