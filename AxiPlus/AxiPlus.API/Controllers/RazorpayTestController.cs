using System.Security.Claims;
using System.Text;
using System.Text.Json;
using AxiPlus.API.Services;
using AxiPlus.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Controllers;

[ApiController]
[Route("api/payments/razorpay-test")]
[Authorize(Roles = "Student")]
public sealed class RazorpayTestController(AppDbContext db, RazorpayTestGateway gateway) : ControllerBase
{
    [HttpPost("orders/{planCode}")]
    public async Task<IActionResult> Create(string planCode, CancellationToken ct)
    {
        if (!gateway.Enabled) return StatusCode(503, new { message = "Razorpay test checkout is not configured." });
        var plan = StudentRegistrationPlan.Find(planCode);
        if (plan is null) return BadRequest(new { message = "Unknown plan." });
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        var student = await db.Students.SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (student is null) return NotFound();
        return Ok(await gateway.CreateAsync(student, plan, ct));
    }

    [HttpPost("verify")]
    public async Task<IActionResult> Verify(VerifyTestPayment request, CancellationToken ct)
    {
        if (!gateway.Enabled) return StatusCode(503);
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();
        var payment = await db.StudentPayments.SingleOrDefaultAsync(x =>
            x.Id == request.PaymentId && x.Student.UserId == userId, ct);
        if (payment is null) return NotFound();
        if (string.IsNullOrWhiteSpace(request.ProviderPaymentId) ||
            !gateway.VerifyCheckout(payment, request.ProviderPaymentId, request.Signature)) return BadRequest();
        if (!await gateway.ReconcileAsync(payment, request.ProviderPaymentId, ct))
            return Conflict(new { message = "The payment has not been captured or does not match this order." });
        return Ok(new { message = "Test payment verified. No real money was charged and paid access is unchanged.", testMode = true });
    }

    [AllowAnonymous]
    [HttpPost("webhook")]
    [RequestSizeLimit(65536)]
    public async Task<IActionResult> Webhook(CancellationToken ct)
    {
        if (!gateway.Enabled) return StatusCode(503);
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var body = await reader.ReadToEndAsync(ct);
        if (!gateway.VerifyWebhook(body, Request.Headers["X-Razorpay-Signature"].ToString())) return Unauthorized();
        JsonDocument document;
        try { document = JsonDocument.Parse(body); }
        catch (JsonException) { return BadRequest(); }
        using (document)
        {
            var root = document.RootElement;
            if (!root.TryGetProperty("event", out var eventName) || eventName.GetString() != "payment.captured") return Ok();
            if (!root.TryGetProperty("payload", out var payload) || !payload.TryGetProperty("payment", out var p) ||
                !p.TryGetProperty("entity", out var entity) || !entity.TryGetProperty("order_id", out var order) ||
                !entity.TryGetProperty("id", out var id) || order.ValueKind != JsonValueKind.String || id.ValueKind != JsonValueKind.String)
                return BadRequest();
            var orderId = order.GetString();
            var payment = await db.StudentPayments.SingleOrDefaultAsync(x => x.ProviderReference == orderId &&
                x.Method.StartsWith("Razorpay Test ("), ct);
            if (payment is null) return NotFound();
            return await gateway.ReconcileAsync(payment, id.GetString()!, ct) ? Ok() : Conflict();
        }
    }
}

public sealed record VerifyTestPayment(Guid PaymentId, string ProviderPaymentId, string Signature);
