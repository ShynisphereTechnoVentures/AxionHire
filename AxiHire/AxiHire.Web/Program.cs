using AxiCore.Diagnostics;
using AxiHire.Web.Components;
using AxiHire.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.AddFilter(level => level >= LogLevel.Warning);
builder.Logging.AddAxiCoreEnvironmentLogging(
    builder.Environment.ContentRootPath,
    "AxiHire.Web");

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var dataProtectionPath = ResolveDataProtectionKeysPath(builder, "AxiHire.Web");

Directory.CreateDirectory(dataProtectionPath);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionPath))
    .SetApplicationName("AxiHire.Web");

builder.Services.AddScoped<AxiHireApiClient>();
builder.Services.AddScoped(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    return new HttpClient
    {
        BaseAddress = new Uri(configuration["ApiSettings:BaseUrl"]!)
    };
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Preserve framework loopback defaults and trust only explicitly configured additional proxies.
    foreach (var proxy in builder.Configuration.GetSection("ReverseProxy:KnownProxies").GetChildren())
    {
        if (!System.Net.IPAddress.TryParse(proxy.Value, out var address))
            throw new InvalidOperationException("ReverseProxy:KnownProxies must contain valid IP addresses.");
        options.KnownProxies.Add(address);
    }
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseForwardedHeaders();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Lifetime.ApplicationStarted.Register(() =>
{
    Console.WriteLine("READY -> AxiHire.Web -> Open http://localhost:5268/");
    Console.WriteLine($"READY -> AxiHire.Web -> Listening URLs: {string.Join(", ", app.Urls)}");
});

app.Run();

/// <summary>
/// Resolves data protection keys path for the current component.
/// </summary>
static string ResolveDataProtectionKeysPath(
    WebApplicationBuilder builder,
    string applicationName)
{
    var configuredPath = builder.Configuration["DataProtection:KeysPath"];
    if (!string.IsNullOrWhiteSpace(configuredPath))
    {
        return configuredPath;
    }

    var homePath = Environment.GetEnvironmentVariable("HOME");
    return !string.IsNullOrWhiteSpace(homePath)
        ? Path.Combine(homePath, ".aspnet", "DataProtection-Keys", applicationName)
        : Path.Combine(builder.Environment.ContentRootPath, "DataProtectionKeys");
}
