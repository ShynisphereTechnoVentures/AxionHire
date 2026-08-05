using System.Net.Http.Json;
using AxiHire.Application.DTOs;

namespace AxiHire.Web.Services;

public sealed class AxiHireApiClient
{
    private readonly HttpClient _httpClient;

    public AxiHireApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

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

    public async Task<AxiHireLoginDto?> LoginAsync(AxiHireLoginRequestDto request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/login", request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<AxiHireLoginDto>()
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
        catch (Exception)
        {
            return null;
        }
    }

    public async Task<AxiHireLoginDto?> ResetPasswordAsync(AxiHireResetPasswordRequestDto request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/auth/reset-password", request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<AxiHireLoginDto>()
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
        catch (Exception)
        {
            return null;
        }
    }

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

    public async Task<List<JobPostingDto>> GetJobsAsync(
        Guid? candidateId = null,
        string search = "",
        string role = "",
        string location = "",
        string workMode = "")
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

    public async Task<List<JobApplicationDto>> GetApplicationsAsync(
        Guid? candidateId = null,
        Guid? organizationId = null)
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

    private static void AddQuery(List<string> query, string name, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            query.Add($"{name}={Uri.EscapeDataString(value.Trim())}");
        }
    }
}
