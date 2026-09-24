using System.Net.Http.Headers;
using AxiPlus.Web.Models;
using AxiPlus.Application.DTOs.Dashboard;
using AxiPlus.Application.DTOs.Examinations;
using SubmitTrackAdvancementTestDto = AxiPlus.Application.DTOs.Students.SubmitTrackAdvancementTestDto;
using StudentOnboardingDto = AxiPlus.Application.DTOs.Students.StudentOnboardingDto;
using TrackAdvancementOptionDto = AxiPlus.Application.DTOs.Students.TrackAdvancementOptionDto;
using TrackAdvancementResultDto = AxiPlus.Application.DTOs.Students.TrackAdvancementResultDto;
using TrackAdvancementTestDto = AxiPlus.Application.DTOs.Students.TrackAdvancementTestDto;

namespace AxiPlus.Web.Services;

public class StudentService
{
    public sealed record TestOrder(Guid PaymentId, string OrderId, string KeyId, long Amount, string Currency, string PlanName, bool TestMode);

    public async Task<TestOrder> CreateTestOrderAsync(string plan)
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Post, $"api/payments/razorpay-test/orders/{Uri.EscapeDataString(plan)}")
            ?? throw new InvalidOperationException("Please sign in.");
        using var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TestOrder>() ?? throw new InvalidOperationException("Missing order.");
    }

    public async Task<string> VerifyTestPaymentAsync(Guid paymentId, string providerPaymentId, string signature)
    {
        using var request = await CreateAuthorizedRequestAsync(HttpMethod.Post, "api/payments/razorpay-test/verify")
            ?? throw new InvalidOperationException("Please sign in.");
        request.Content = JsonContent.Create(new { paymentId, providerPaymentId, signature });
        using var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return "Test payment verified. No real money was charged and paid access is unchanged.";
    }
    private readonly HttpClient _httpClient;

    private readonly AuthService _authService;

    /// <summary>
    /// Initializes a new instance of StudentService.
    /// </summary>
    public StudentService(
        HttpClient httpClient,
        AuthService authService)
    {
        _httpClient = httpClient;

        _authService = authService;
    }

    /// <summary>
    /// Retrieves profile for StudentService.
    /// </summary>
    public async Task<StudentProfileDto?>
        GetProfileAsync()
    {
        try
        {
            var token =
                await _authService.GetTokenAsync();


            if (string.IsNullOrEmpty(token))
                return null;

            var request =
                new HttpRequestMessage(
                    HttpMethod.Get,
                    "api/students/me");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var response =
                await _httpClient.SendAsync(request);

            Console.WriteLine(
                response.StatusCode);

            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content
                .ReadFromJsonAsync<StudentProfileDto>();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);

            return null;
        }
    }

    /// <summary>
    /// Updates billing for StudentService.
    /// </summary>
    public async Task<StudentBillingModel?> UpdateBillingAsync(
        UpdateStudentBillingModel model)
    {
        var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Put,
            "api/students/me/billing");

        if (request == null)
        {
            return null;
        }

        request.Content = JsonContent.Create(model);

        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content
            .ReadFromJsonAsync<StudentBillingModel>();
    }

    /// <summary>
    /// Retrieves onboarding for StudentService.
    /// </summary>
    public async Task<StudentOnboardingDto?> GetOnboardingAsync()
    {
        var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "api/students/me/onboarding");

        if (request == null)
        {
            return null;
        }

        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content
            .ReadFromJsonAsync<StudentOnboardingDto>();
    }

    /// <summary>
    /// Saves onboarding for StudentService.
    /// </summary>
    public async Task<StudentOnboardingDto?> SaveOnboardingAsync(
        StudentOnboardingDto model)
    {
        var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Put,
            "api/students/me/onboarding");

        if (request == null)
        {
            return null;
        }

        request.Content = JsonContent.Create(model);

        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content
            .ReadFromJsonAsync<StudentOnboardingDto>();
    }

    /// <summary>
    /// Starts upi payment for StudentService.
    /// </summary>
    public async Task<StudentPaymentModel?> StartUpiPaymentAsync(
        UpdateStudentBillingModel model)
    {
        var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "api/students/me/payments/upi");

        if (request == null)
        {
            return null;
        }

        request.Content = JsonContent.Create(model);

        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content
            .ReadFromJsonAsync<StudentPaymentModel>();
    }

    /// <summary>
    /// Retrieves payments for StudentService.
    /// </summary>
    public async Task<List<StudentPaymentModel>> GetPaymentsAsync()
    {
        var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "api/students/me/payments");

        if (request == null)
        {
            return new List<StudentPaymentModel>();
        }

        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return new List<StudentPaymentModel>();
        }

        return await response.Content
            .ReadFromJsonAsync<List<StudentPaymentModel>>()
            ?? new List<StudentPaymentModel>();
    }

    /// <summary>
    /// Retrieves upcoming payment for StudentService.
    /// </summary>
    public async Task<StudentPaymentModel?> GetUpcomingPaymentAsync()
    {
        var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "api/students/me/payments/upcoming");

        if (request == null)
        {
            return null;
        }

        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content
            .ReadFromJsonAsync<StudentPaymentModel>();
    }

    /// <summary>
    /// Retrieves plans for StudentService.
    /// </summary>
    public async Task<List<StudentPlanModel>> GetPlansAsync()
    {
        var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "api/students/me/plans");

        if (request == null)
        {
            return new List<StudentPlanModel>();
        }

        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return new List<StudentPlanModel>();
        }

        return await response.Content
            .ReadFromJsonAsync<List<StudentPlanModel>>()
            ?? new List<StudentPlanModel>();
    }

    /// <summary>
    /// Performs the select plan operation for StudentService.
    /// </summary>
    public async Task<StudentBillingModel?> SelectPlanAsync(string planCode)
    {
        var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            $"api/students/me/plans/{planCode}");

        if (request == null)
        {
            return null;
        }

        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content
            .ReadFromJsonAsync<StudentBillingModel>();
    }

    /// <summary>
    /// Retrieves track advancement options for StudentService.
    /// </summary>
    public async Task<List<TrackAdvancementOptionDto>> GetTrackAdvancementOptionsAsync()
    {
        var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "api/students/me/track-advancement/options");

        if (request == null)
        {
            return new List<TrackAdvancementOptionDto>();
        }

        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return new List<TrackAdvancementOptionDto>();
        }

        return await response.Content
            .ReadFromJsonAsync<List<TrackAdvancementOptionDto>>()
            ?? new List<TrackAdvancementOptionDto>();
    }

    /// <summary>
    /// Retrieves track advancement test for StudentService.
    /// </summary>
    public async Task<TrackAdvancementTestDto?> GetTrackAdvancementTestAsync(
        int targetTrackId)
    {
        var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            $"api/students/me/track-advancement/test/{targetTrackId}");

        if (request == null)
        {
            return null;
        }

        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content
            .ReadFromJsonAsync<TrackAdvancementTestDto>();
    }

    /// <summary>
    /// Submits track advancement test for StudentService.
    /// </summary>
    public async Task<TrackAdvancementResultDto?> SubmitTrackAdvancementTestAsync(
        SubmitTrackAdvancementTestDto model)
    {
        var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "api/students/me/track-advancement/submit");

        if (request == null)
        {
            return null;
        }

        request.Content = JsonContent.Create(model);
        var response = await _httpClient.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content
            .ReadFromJsonAsync<TrackAdvancementResultDto>();
    }


    /// <summary>
    /// Retrieves dashboard for StudentService.
    /// </summary>
    public async Task<StudentDashboardDto?>
    GetDashboardAsync()
    {

        Console.WriteLine("GetDashboardAsync");
        try
        {
            var token =
                await _authService.GetTokenAsync();

            if (string.IsNullOrWhiteSpace(token))
                return null;

            var request =
                new HttpRequestMessage(
                    HttpMethod.Get,
                    "api/dashboard/student/me");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            var response =
                await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {

                Console.WriteLine("GetDashboardAsync = code = " + response.IsSuccessStatusCode);
                return null;
            }

            return await response.Content
                .ReadFromJsonAsync<StudentDashboardDto>();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Retrieves module examination for StudentService.
    /// </summary>
    public async Task<ModuleExaminationDto?> GetModuleExaminationAsync(int moduleId)
    {
        var request = await CreateAuthorizedRequestAsync(HttpMethod.Get, $"api/module-examinations/modules/{moduleId}");
        if (request is null) return null;
        var response = await _httpClient.SendAsync(request);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<ModuleExaminationDto>() : null;
    }

    /// <summary>
    /// Submits module examination for StudentService.
    /// </summary>
    public async Task<ModuleExaminationResultDto?> SubmitModuleExaminationAsync(int moduleId, SubmitModuleExaminationDto model)
    {
        var request = await CreateAuthorizedRequestAsync(HttpMethod.Post, $"api/module-examinations/modules/{moduleId}/submit");
        if (request is null) return null;
        request.Content = JsonContent.Create(model);
        var response = await _httpClient.SendAsync(request);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<ModuleExaminationResultDto>() : null;
    }
    /// <summary>
    /// Creates authorized request for StudentService.
    /// </summary>
    private async Task<HttpRequestMessage?> CreateAuthorizedRequestAsync(
        HttpMethod method,
        string url)
    {
        var token = await _authService.GetTokenAsync();

        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return request;
    }
}
