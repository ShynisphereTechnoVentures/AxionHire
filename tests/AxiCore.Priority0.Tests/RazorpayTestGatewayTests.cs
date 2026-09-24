using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AxiPlus.API.Services;
using AxiPlus.Domain.Entities;
using AxiPlus.Domain.Enums;
using AxiPlus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AxiCore.Priority0.Tests;

public sealed class RazorpayTestGatewayTests
{
    [Theory]
    [InlineData("rzp_live_123", true, false)]
    [InlineData("rzp_test_123", false, false)]
    [InlineData("rzp_test_123", true, true)]
    public void Live_keys_and_disabled_configuration_cannot_make_requests(string key, bool enabled, bool expected)
    {
        using var db = Database();
        var gateway = Gateway(db, new FakeProvider(), key, enabled);
        Assert.Equal(expected, gateway.Enabled);
    }

    [Theory]
    [InlineData("authorized", "order_saved", 99900, "INR", false)]
    [InlineData("captured", "order_other", 99900, "INR", false)]
    [InlineData("captured", "order_saved", 1, "INR", false)]
    [InlineData("captured", "order_saved", 99900, "USD", false)]
    [InlineData("captured", "order_saved", 99900, "INR", true)]
    public async Task Settlement_requires_matching_captured_payment_and_never_changes_billing(
        string status, string order, int amount, string currency, bool accepted)
    {
        using var db = Database();
        var billing = new StudentBillingAccount { NextDueDate = DateTime.UtcNow.AddDays(-10), MonthlyFee = 999 };
        var originalDate = billing.NextDueDate;
        var payment = new StudentPayment { StudentId = billing.StudentId, Amount = 999,
            Method = "Razorpay Test (basic)", ProviderReference = "order_saved", Status = PaymentStatus.Pending };
        db.Add(billing); db.Add(payment); await db.SaveChangesAsync();
        var gateway = Gateway(db, new FakeProvider(status, order, amount, currency));
        Assert.Equal(accepted, await gateway.ReconcileAsync(payment, "pay_test", default));
        Assert.Equal(accepted ? PaymentStatus.TestPaid : PaymentStatus.Pending, payment.Status);
        var paidAt = payment.PaidAt;
        Assert.Equal(accepted, await gateway.ReconcileAsync(payment, "pay_test", default));
        Assert.Equal(paidAt, payment.PaidAt);
        Assert.Equal(originalDate, billing.NextDueDate);
        Assert.Equal(BillingStatus.Trial, billing.Status);
        Assert.NotEqual(PaymentStatus.Paid, payment.Status);
    }

    [Fact]
    public void Signatures_are_bound_to_the_saved_order_and_raw_payload()
    {
        const string secret = "test-secret";
        var signature = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes("order_saved|pay_test")));
        Assert.True(RazorpayTestGateway.VerifySignature("order_saved|pay_test", signature, secret));
        Assert.False(RazorpayTestGateway.VerifySignature("order_other|pay_test", signature, secret));
        Assert.False(RazorpayTestGateway.VerifySignature("order_saved|pay_other", signature, secret));
        Assert.False(RazorpayTestGateway.VerifySignature("order_saved|pay_test", new string('z', 64), secret));
        Assert.False(RazorpayTestGateway.VerifySignature("order_saved|pay_test", signature, null));
    }

    private static AppDbContext Database() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static RazorpayTestGateway Gateway(AppDbContext db, FakeProvider provider, string key = "rzp_test_123", bool enabled = true) =>
        new(new HttpClient(provider), new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["Razorpay:Enabled"] = enabled.ToString(), ["Razorpay:KeyId"] = key, ["Razorpay:KeySecret"] = "test-secret" }).Build(), db);

    private sealed class FakeProvider(string status = "captured", string order = "order_saved", int amount = 99900, string currency = "INR") : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(new
            { status, order_id = order, amount, currency, captured = status == "captured" })) });
    }
}
