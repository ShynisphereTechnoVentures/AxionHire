using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using AxiHire.Domain.Entities;
using Microsoft.IdentityModel.Tokens;

namespace AxiHire.API.Services;

// One-way synchronization to an administrator-configured organization calendar.
public sealed class GoogleInterviewCalendar(HttpClient http, IConfiguration config)
{
    public bool IsConfigured(Guid organizationId) =>
        config.GetValue<bool>("GoogleCalendar:Enabled") &&
        !string.IsNullOrWhiteSpace(config["GoogleCalendar:ServiceAccountEmail"]) &&
        !string.IsNullOrWhiteSpace(config["GoogleCalendar:PrivateKey"]) &&
        !string.IsNullOrWhiteSpace(config[$"GoogleCalendar:Organizations:{organizationId}"]);

    public async Task SyncAsync(Guid organizationId, JobInterview interview, CancellationToken ct)
    {
        if (!IsConfigured(organizationId)) throw new InvalidOperationException("Organization calendar is not configured.");
        var token = await GetTokenAsync(ct);
        var calendar = Uri.EscapeDataString(config[$"GoogleCalendar:Organizations:{organizationId}"]!);
        var collection = $"https://www.googleapis.com/calendar/v3/calendars/{calendar}/events";
        var item = collection + "/" + interview.Id.ToString("N") + "?sendUpdates=none";
        if (interview.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
        {
            using var deleted = await SendAsync(HttpMethod.Delete, item, token, null, ct);
            if (deleted.StatusCode is not (HttpStatusCode.NotFound or HttpStatusCode.Gone)) deleted.EnsureSuccessStatusCode();
            return;
        }
        var body = EventBody(interview);
        using var updated = await SendAsync(HttpMethod.Put, item, token, body, ct);
        if (updated.StatusCode == HttpStatusCode.NotFound)
        {
            using var inserted = await SendAsync(HttpMethod.Post, collection + "?sendUpdates=none", token, body, ct);
            if (inserted.StatusCode == HttpStatusCode.Conflict)
            {
                using var retry = await SendAsync(HttpMethod.Put, item, token, body, ct);
                retry.EnsureSuccessStatusCode();
            }
            else inserted.EnsureSuccessStatusCode();
        }
        else updated.EnsureSuccessStatusCode();
    }

    public static object EventBody(JobInterview interview) => new
    {
        id = interview.Id.ToString("N"), summary = "AxiHire interview · " + interview.JobApplication.JobPosting.Title,
        description = "Managed by AxiHire. Update the interview in AxiHire, then sync to refresh this event.",
        location = interview.LocationOrMeetingLink, visibility = "private",
        start = new { dateTime = DateTime.SpecifyKind(interview.ScheduledAt, DateTimeKind.Utc).ToString("O"), timeZone = "UTC" },
        end = new { dateTime = DateTime.SpecifyKind(interview.ScheduledAt, DateTimeKind.Utc).AddMinutes(interview.DurationMinutes).ToString("O"), timeZone = "UTC" }
    };

    private async Task<string> GetTokenAsync(CancellationToken ct)
    {
        using var rsa = RSA.Create();
        rsa.ImportFromPem(config["GoogleCalendar:PrivateKey"]!.Replace("\\n", "\n"));
        var now = DateTime.UtcNow;
        var jwt = new JwtSecurityTokenHandler().CreateEncodedJwt(new SecurityTokenDescriptor
        {
            Issuer = config["GoogleCalendar:ServiceAccountEmail"], Audience = "https://oauth2.googleapis.com/token",
            IssuedAt = now, NotBefore = now.AddSeconds(-30), Expires = now.AddMinutes(5),
            Claims = new Dictionary<string, object> { ["scope"] = "https://www.googleapis.com/auth/calendar.events" },
            SigningCredentials = new SigningCredentials(new RsaSecurityKey(rsa), SecurityAlgorithms.RsaSha256)
        });
        using var response = await http.PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer", ["assertion"] = jwt }), ct);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.GetProperty("access_token").GetString()!;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string token, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await http.SendAsync(request, ct);
    }
}
