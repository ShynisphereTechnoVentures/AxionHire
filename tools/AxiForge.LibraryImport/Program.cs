using System.Text.Json;
using AxiForge.Infrastructure.Content;
using AxiForge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

if (args.Length is < 1 or > 2 || args[0] != "--local" || (args.Length == 2 && args[1] != "--add-csharp"))
    throw new InvalidOperationException("Run from the repository root with --local, optionally --add-csharp for existing library problems.");
using var config = JsonDocument.Parse(File.ReadAllText("AxiForge/AxiForge.API/appsettings.json"));
var connection = Environment.GetEnvironmentVariable("ConnectionStrings__AxiForgeDb")
    ?? config.RootElement.GetProperty("ConnectionStrings").GetProperty("AxiForgeDb").GetString();
var settings = new NpgsqlConnectionStringBuilder(connection);
if (settings.Host is not ("localhost" or "127.0.0.1" or "::1"))
    throw new InvalidOperationException("This importer only accepts a loopback database.");
await using var db = new AxiForgeDbContext(new DbContextOptionsBuilder<AxiForgeDbContext>().UseNpgsql(connection).Options);
if (args.Contains("--add-csharp"))
{
    var count = await FoundationProblemLibrary.AddCSharpStartersAsync(db);
    Console.WriteLine($"Added C# to {count} unchanged foundation problems. Custom content and existing C# preserved. Judge0 pending.");
}
else
{
    var count = await FoundationProblemLibrary.ImportAsync(db);
    Console.WriteLine($"Imported {count} foundation problems. Existing slugs preserved. Local reference validation only; Judge0 pending.");
}
