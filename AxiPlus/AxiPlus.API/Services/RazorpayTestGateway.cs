using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Services;

// Test settlement never writes billing dates or product entitlements.
public sealed class RazorpayTestGateway(HttpClient http, IConfiguration configuration, AppDbContext db)
{
    public bool Enabled => configuration.GetValue<bool>("Razorpay:Enabled") &&
        configuration["Razorpay:KeyId"]?.StartsWith("rzp_test_", StringComparison.Ordinal) == true &&
        !string.IsNullOrWhiteSpace(configuration["Razorpay:KeySecret"]);

    public async Task<object> CreateAsync(Student student, StudentRegistrationPlan plan, CancellationToken ct)
    {
        var payment = new StudentPayment
        {
            StudentId = student.Id, Amount = plan.MonthlyFee, Currency = "INR",
            Method = $"Razorpay Test ({plan.Code})", Status = PaymentStatus.Initiated,
            DueDate = DateTime.UtcNow, GraceEndsAt = DateTime.UtcNow
        };
        using var order = await SendAsync(HttpMethod.Post, "orders", new
        {
            amount = checked((long)(plan.MonthlyFee * 100)), currency = "INR",
            receipt = payment.Id.ToString("N"), notes = new { purpose = "AxiCore test checkout" }
        }, ct);
        payment.ProviderReference = order.RootElement.GetProperty("id").GetString()!;
        payment.Status = PaymentStatus.Pending;
        db.StudentPayments.Add(payment);
        await db.SaveChangesAsync(ct);
        return new { paymentId = payment.Id, orderId = payment.ProviderReference,
            keyId = configuration["Razorpay:KeyId"], amount = (long)(payment.Amount * 100),
            currency = payment.Currency, planName = plan.Name, testMode = true };
    }

    public static bool VerifySignature(string payload, string? signature, string? secret)
    {
        if (string.IsNullOrEmpty(secret) || signature?.Length != 64) return false;
        try
        {
            var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(payload));
            return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature));
        }
        catch (FormatException) { return false; }
    }

    public bool VerifyCheckout(StudentPayment payment, string paymentId, string? signature) =>
        VerifySignature(payment.ProviderReference + "|" + paymentId, signature, configuration["Razorpay:KeySecret"]);
    public bool VerifyWebhook(string body, string? signature) =>
        VerifySignature(body, signature, configuration["Razorpay:WebhookSecret"]);

    public async Task<bool> ReconcileAsync(StudentPayment payment, string providerPaymentId, CancellationToken ct)
    {
        if (!Enabled || !payment.Method.StartsWith("Razorpay Test (", StringComparison.Ordinal)) return false;
        if (providerPaymentId.Length > 80 || !providerPaymentId.StartsWith("pay_", StringComparison.Ordinal) ||
            providerPaymentId.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_')) return false;
        using var result = await SendAsync(HttpMethod.Get, "payments/" + providerPaymentId, null, ct);
        var value = result.RootElement;
        if (value.GetProperty("order_id").GetString() != payment.ProviderReference ||
            value.GetProperty("amount").GetInt64() != checked((long)(payment.Amount * 100)) ||
            value.GetProperty("currency").GetString() != payment.Currency ||
            value.GetProperty("status").GetString() != "captured" || !value.GetProperty("captured").GetBoolean()) return false;
        if (payment.Status == PaymentStatus.TestPaid) return true;
        payment.Status = PaymentStatus.TestPaid;
        payment.PaidAt = DateTime.UtcNow;
        payment.UpdatedAt = DateTime.UtcNow;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            await db.Entry(payment).ReloadAsync(ct);
            return payment.Status == PaymentStatus.TestPaid;
        }
        return true;
    }

    private async Task<JsonDocument> SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        if (!Enabled) throw new InvalidOperationException("Razorpay test checkout is not configured.");
        using var request = new HttpRequestMessage(method, "https://api.razorpay.com/v1/" + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(
            Encoding.UTF8.GetBytes(configuration["Razorpay:KeyId"] + ":" + configuration["Razorpay:KeySecret"])));
        if (body is not null) request.Content = JsonContent.Create(body);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
    }
}
