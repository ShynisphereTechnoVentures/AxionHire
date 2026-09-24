using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AxiHire.Application.DTOs;

namespace AxiHire.Web.Services;

public sealed class AxiHireApiClient
{
    public sealed record RegistrationResult(string Message);
    public Task<RegistrationResult?> RegisterRecruiterAsync(RecruiterRegistrationDto request) =>
        SendAsync<RegistrationResult>(HttpMethod.Post, "api/auth/register-recruiter", request);
    public sealed record CalendarSyncResult(string Message);
    public Task<CalendarSyncResult?> SyncGoogleCalendarAsync(Guid applicationId) =>
        SendAsync<CalendarSyncResult>(HttpMethod.Post, $"api/applications/{applicationId}/interview/google-calendar", new { });
    private readonly HttpClient _httpClient;

    public string LastError { get; private set; } = string.Empty;

    /// <summary>
    /// Initializes a new instance of AxiHireApiClient.
    /// </summary>
    public AxiHireApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Retrieves candidates for AxiHireApiClient.
    /// </summary>
    public async Task<List<CandidateSummaryDto>> GetCandidatesAsync()
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<List<CandidateSummaryDto>>(
                "api/candidates") ?? new List<CandidateSummaryDto>();
        }
        catch (HttpRequestException)
        {
            return new List<CandidateSummaryDto>();
        }
        catch (TaskCanceledException)
        {
            return new List<CandidateSummaryDto>();
        }
    }

    /// <summary>
    /// Retrieves demo logins for AxiHireApiClient.
    /// </summary>
    public async Task<List<AxiHireLoginDto>> GetDemoLoginsAsync()
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<List<AxiHireLoginDto>>(
                "api/demo-logins") ?? new List<AxiHireLoginDto>();
        }
        catch (HttpRequestException)
        {
            return new List<AxiHireLoginDto>();
        }
        catch (TaskCanceledException)
        {
            return new List<AxiHireLoginDto>();
        }
    }

    /// <summary>
    /// Authenticates data for AxiHireApiClient.
    /// </summary>
    public async Task<AxiHireLoginDto?> LoginAsync(AxiHireLoginRequestDto request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/login", request);
            var login = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<AxiHireLoginDto>()
                : null;
            if (login != null)
            {
                SetSession(login);
            }

            return login;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Resets password for AxiHireApiClient.
    /// </summary>
    public async Task<AxiHireLoginDto?> ResetPasswordAsync(AxiHireResetPasswordRequestDto request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/reset-password", request);
            var login = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<AxiHireLoginDto>()
                : null;
            if (login != null)
            {
                SetSession(login);
            }

            return login;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Retrieves candidate for AxiHireApiClient.
    /// </summary>
    public async Task<CandidateDetailDto?> GetCandidateAsync(Guid candidateId)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<CandidateDetailDto>(
                $"api/candidates/{candidateId}");
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }

    /// <summary>
    /// Verifies candidate for AxiHireApiClient.
    /// </summary>
    public async Task<CandidateDetailDto?> VerifyCandidateAsync(string verificationCode)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<CandidateDetailDto>(
                $"api/verify/{Uri.EscapeDataString(verificationCode)}");
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }

    /// <summary>
    /// Retrieves passport analytics for AxiHireApiClient.
    /// </summary>
    public async Task<AxiPassportAnalyticsDto?> GetPassportAnalyticsAsync(
        Guid candidateId,
        bool refresh = false)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<AxiPassportAnalyticsDto>(
                $"api/passport/candidates/{candidateId}/analytics?refresh={refresh.ToString().ToLowerInvariant()}");
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }

    /// <summary>
    /// Creates invite for AxiHireApiClient.
    /// </summary>
    public async Task<CandidateInviteDto?> CreateInviteAsync(
        Guid candidateId,
        CreateCandidateInviteRequestDto request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                $"api/candidates/{candidateId}/invites",
                request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<CandidateInviteDto>()
                : null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }

    /// <summary>
    /// Adds note for AxiHireApiClient.
    /// </summary>
    public async Task<CandidateNoteDto?> AddNoteAsync(
        Guid candidateId,
        SaveCandidateNoteRequestDto request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                $"api/candidates/{candidateId}/notes",
                request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<CandidateNoteDto>()
                : null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }

    /// <summary>
    /// Sets shortlist for AxiHireApiClient.
    /// </summary>
    public async Task<bool> SetShortlistAsync(
        Guid candidateId,
        ShortlistCandidateRequestDto request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                $"api/candidates/{candidateId}/shortlist",
                request);

            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
    }

    /// <summary>
    /// Retrieves jobs for AxiHireApiClient.
    /// </summary>
    public async Task<List<JobPostingDto>> GetJobsAsync(
        Guid? candidateId = null,
        string search = "",
        string role = "",
        string location = "",
        string workMode = "",
        string experience = "")
    {
        try
        {
            var query = new List<string>();
            if (candidateId.HasValue)
            {
                query.Add($"candidateId={candidateId.Value}");
            }

            AddQuery(query, "search", search);
            AddQuery(query, "role", role);
            AddQuery(query, "location", location);
            AddQuery(query, "workMode", workMode);
            AddQuery(query, "experience", experience);
            var path = query.Count == 0 ? "api/jobs" : $"api/jobs?{string.Join("&", query)}";
            return await _httpClient.GetFromJsonAsync<List<JobPostingDto>>(path) ??
                new List<JobPostingDto>();
        }
        catch (HttpRequestException)
        {
            return new List<JobPostingDto>();
        }
        catch (TaskCanceledException)
        {
            return new List<JobPostingDto>();
        }
    }

    /// <summary>
    /// Applies to job for AxiHireApiClient.
    /// </summary>
    public async Task<JobApplicationDto?> ApplyToJobAsync(
        Guid jobId,
        ApplyJobRequestDto request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                $"api/jobs/{jobId}/applications",
                request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<JobApplicationDto>()
                : null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }

    /// <summary>
    /// Retrieves applications for AxiHireApiClient.
    /// </summary>
    public async Task<List<JobApplicationDto>> GetApplicationsAsync(
        Guid? candidateId = null,
        Guid? organizationId = null,
        Guid? jobId = null,
        string status = "")
    {
        try
        {
            var query = new List<string>();
            if (candidateId.HasValue)
            {
                query.Add($"candidateId={candidateId.Value}");
            }

            if (organizationId.HasValue)
            {
                query.Add($"organizationId={organizationId.Value}");
            }

            if (jobId.HasValue)
            {
                query.Add($"jobId={jobId.Value}");
            }

            AddQuery(query, "status", status);
            var path = query.Count == 0 ? "api/applications" : $"api/applications?{string.Join("&", query)}";
            return await _httpClient.GetFromJsonAsync<List<JobApplicationDto>>(path) ??
                new List<JobApplicationDto>();
        }
        catch (HttpRequestException)
        {
            return new List<JobApplicationDto>();
        }
        catch (TaskCanceledException)
        {
            return new List<JobApplicationDto>();
        }
    }

    /// <summary>
    /// Returns every job owned by the authenticated recruiter organization.
    /// </summary>
    public async Task<List<JobPostingDto>> GetEmployerJobsAsync()
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<List<JobPostingDto>>("api/employer/jobs") ?? new();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            LastError = "Employer jobs could not be loaded.";
            return new();
        }
    }

    /// <summary>
    /// Creates a recruiter-owned job posting.
    /// </summary>
    public async Task<JobPostingDto?> CreateJobAsync(CreateJobPostingRequestDto request) =>
        await SendAsync<JobPostingDto>(HttpMethod.Post, "api/jobs", request);

    /// <summary>
    /// Manually closes a recruiter-owned job posting with a structured reason.
    /// </summary>
    public async Task<JobPostingDto?> CloseJobAsync(Guid jobId, CloseJobPostingRequestDto request) =>
        await SendAsync<JobPostingDto>(HttpMethod.Put, $"api/jobs/{jobId}/close", request);

    /// <summary>
    /// Moves an application through review, shortlist, selection, rejection, or hiring.
    /// </summary>
    public async Task<JobApplicationDto?> UpdateApplicationStatusAsync(
        Guid applicationId,
        UpdateApplicationStatusRequestDto request) =>
        await SendAsync<JobApplicationDto>(HttpMethod.Put, $"api/applications/{applicationId}/status", request);

    /// <summary>
    /// Creates or reschedules an application interview.
    /// </summary>
    public async Task<JobApplicationDto?> ScheduleInterviewAsync(
        Guid applicationId,
        ScheduleInterviewRequestDto request) =>
        await SendAsync<JobApplicationDto>(HttpMethod.Put, $"api/applications/{applicationId}/interview", request);

    /// <summary>
    /// Saves employer or candidate interview status and feedback.
    /// </summary>
    public async Task<JobApplicationDto?> UpdateInterviewAsync(
        Guid applicationId,
        UpdateInterviewStatusRequestDto request) =>
        await SendAsync<JobApplicationDto>(HttpMethod.Put, $"api/applications/{applicationId}/interview/status", request);

    /// <summary>
    /// Releases an offer letter for a selected candidate.
    /// </summary>
    public async Task<JobApplicationDto?> ReleaseOfferAsync(
        Guid applicationId,
        ReleaseOfferRequestDto request) =>
        await SendAsync<JobApplicationDto>(HttpMethod.Post, $"api/applications/{applicationId}/offer", request);

    /// <summary>
    /// Records the candidate acceptance or rejection of an offer.
    /// </summary>
    public async Task<JobApplicationDto?> RespondToOfferAsync(
        Guid applicationId,
        UpdateOfferStatusRequestDto request) =>
        await SendAsync<JobApplicationDto>(HttpMethod.Put, $"api/applications/{applicationId}/offer/status", request);

    /// <summary>
    /// Removes the current bearer token when the user leaves the portal.
    /// </summary>
    public void Logout()
    {
        _httpClient.DefaultRequestHeaders.Authorization = null;
        LastError = string.Empty;
    }

    /// <summary>
    /// Calculates role fit for AxiHireApiClient.
    /// </summary>
    public async Task<RoleFitDto?> CalculateRoleFitAsync(Guid jobId, RoleFitRequestDto request)
    {
        var response = await _httpClient.PostAsJsonAsync($"api/jobs/{jobId}/fit", request);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<RoleFitDto>() : null;
    }

    /// <summary>
    /// Compares candidates for AxiHireApiClient.
    /// </summary>
    public async Task<List<RoleFitDto>> CompareCandidatesAsync(Guid jobId, CandidateComparisonRequestDto request)
    {
        var response = await _httpClient.PostAsJsonAsync($"api/jobs/{jobId}/compare", request);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<List<RoleFitDto>>() ?? new() : new();
    }

    /// <summary>
    /// Attaches the authenticated session token to every subsequent AxiHire API call.
    /// </summary>
    private void SetSession(AxiHireLoginDto login)
    {
        _httpClient.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(login.Token)
            ? null
            : new AuthenticationHeaderValue("Bearer", login.Token);
        LastError = string.Empty;
    }

    /// <summary>
    /// Sends a JSON workflow request and captures the API validation message for the UI.
    /// </summary>
    private async Task<T?> SendAsync<T>(HttpMethod method, string path, object request)
    {
        LastError = string.Empty;
        try
        {
            using var message = new HttpRequestMessage(method, path)
            {
                Content = JsonContent.Create(request)
            };
            using var response = await _httpClient.SendAsync(message);
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<T>();
            }

            var body = await response.Content.ReadAsStringAsync();
            try
            {
                using var json = JsonDocument.Parse(body);
                LastError = json.RootElement.TryGetProperty("message", out var messageElement)
                    ? messageElement.GetString() ?? "The workflow update could not be completed."
                    : "The workflow update could not be completed.";
            }
            catch (JsonException)
            {
                LastError = "The workflow update could not be completed.";
            }

            return default;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            LastError = "AxiHire could not reach the hiring service.";
            return default;
        }
    }

    /// <summary>
    /// Adds query for AxiHireApiClient.
    /// </summary>
    private static void AddQuery(List<string> query, string name, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            query.Add($"{name}={Uri.EscapeDataString(value.Trim())}");
        }
    }
}
