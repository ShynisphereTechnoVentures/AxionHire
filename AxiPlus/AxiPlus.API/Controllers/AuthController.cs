using AxiPlus.Application.DTOs.Auth;
using AxiPlus.Application.Services;
using AxiCore.Diagnostics;
using AxiPlus.Infrastructure.Data;
using AxiPlus.Domain.Enums;
using AxiCore.Identity;
using AxiCore.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AxiPlus.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AxiCoreDbContext _axiCoreContext;
    private readonly JwtService _jwtService;
    private readonly ILogger<AuthController> _logger;


    public AuthController(
        AppDbContext context,
        AxiCoreDbContext axiCoreContext,
        JwtService jwtService,
        ILogger<AuthController> logger)
    {
        _context = context;
        _axiCoreContext = axiCoreContext;
        _jwtService = jwtService;
        _logger = logger;
    }

    /// <summary>
    /// Authenticates an AxiPlus user with email and password.
    /// Returns a JWT login response when credentials, account status, and student billing access are valid.
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequestDto request)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(AuthController), nameof(Login));
        try
        {
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var user = await _context.Users
                .Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Email.ToLower() == normalizedEmail);

            if (user == null)
            {
                Console.WriteLine("Invalid email or password");
                return Unauthorized("Invalid email or password");
            }

            var axiCoreUser = await _axiCoreContext.Users
                .FirstOrDefaultAsync(x => x.Email.ToLower() == normalizedEmail);

            var validPassword = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);

            if (!validPassword &&
                axiCoreUser != null &&
                BCrypt.Net.BCrypt.Verify(request.Password, axiCoreUser.PasswordHash))
            {
                user.PasswordHash = axiCoreUser.PasswordHash;
                user.MustResetPassword = axiCoreUser.MustResetPassword;
                validPassword = true;
            }

            if (!validPassword)
            {
                Console.WriteLine("InvalidPassword");
                return Unauthorized("Invalid email or password");
            }

            if (!user.IsActive)
            {
                Console.WriteLine("Account is inactive.");
                return Unauthorized("Account is inactive.");
            }

            if (user.Role.Name == "Student")
            {
                var access = axiCoreUser == null
                    ? null
                    : await _axiCoreContext.UserProductAccess
                        .FirstOrDefaultAsync(
                            x => x.UserId == axiCoreUser.Id &&
                                x.ProductCode == AxiCoreProductCodes.AxiPlus);

                if (!IsActiveAccess(access?.Status))
                {
                    return Unauthorized(
                        "Your current plan does not include AxiPlus training. Please upgrade to access tracks, batches, lessons, and mentor support.");
                }

                if (user.MustResetPassword ||
                    axiCoreUser?.MustResetPassword == true)
                {
                    return Ok(new LoginResponseDto
                    {
                        FullName = user.FullName,
                        Email = user.Email,
                        Role = user.Role.Name,
                        MustResetPassword = true
                    });
                }

                Console.WriteLine("valid Student");
                var billing = await _context.StudentBillingAccounts
                    .Include(x => x.Student)
                    .FirstOrDefaultAsync(x => x.Student.UserId == user.Id);

                if (billing != null &&
                    billing.Status != BillingStatus.Active &&
                    billing.Status != BillingStatus.Trial &&
                    DateTime.UtcNow > billing.GraceEndsAt)
                {
                    billing.Status = BillingStatus.Locked;
                    await _context.SaveChangesAsync();

                    return Unauthorized(
                        "Payment window expired. Please complete payment to continue.");
                }
            }

            if (axiCoreUser != null)
            {
                axiCoreUser.LastLoginAt = DateTime.UtcNow;
                await _axiCoreContext.SaveChangesAsync();
            }

            var token = _jwtService.GenerateToken(user);

            var response = new LoginResponseDto
            {
                Token = token,
                FullName = user.FullName,
                Role = user.Role.Name,
                Email = user.Email,
                MustResetPassword = false
            };

            Console.WriteLine("valid Student : " + user.FullName);
            return Ok(response);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Exception : " + ex);
            trace.Exception(ex);
            throw;
        }
    }

    /// <summary>
    /// Replaces a generated temporary password after first login.
    /// Returns success only when the temporary password matches the local or shared account.
    /// </summary>
    [HttpPost("first-login-reset")]
    public async Task<IActionResult> ResetFirstLoginPassword(
        FirstLoginPasswordResetRequestDto request)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(AuthController), nameof(ResetFirstLoginPassword));
        try
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.TemporaryPassword) ||
                string.IsNullOrWhiteSpace(request.NewPassword))
            {
                return BadRequest("Email, temporary password, and new password are required.");
            }

            if (request.NewPassword.Length < 8)
            {
                return BadRequest("New password must be at least 8 characters.");
            }

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var user = await _context.Users
                .Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Email.ToLower() == normalizedEmail);

            var axiCoreUser = await _axiCoreContext.Users
                .FirstOrDefaultAsync(x => x.Email.ToLower() == normalizedEmail);

            if (user == null)
            {
                return Unauthorized("Invalid temporary credentials.");
            }

            var localPasswordValid = BCrypt.Net.BCrypt.Verify(
                request.TemporaryPassword,
                user.PasswordHash);
            var corePasswordValid = axiCoreUser != null &&
                BCrypt.Net.BCrypt.Verify(
                    request.TemporaryPassword,
                    axiCoreUser.PasswordHash);

            if (!localPasswordValid && !corePasswordValid)
            {
                return Unauthorized("Invalid temporary credentials.");
            }

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            user.PasswordHash = passwordHash;
            user.MustResetPassword = false;

            if (axiCoreUser != null)
            {
                axiCoreUser.PasswordHash = passwordHash;
                axiCoreUser.MustResetPassword = false;
                axiCoreUser.EmailConfirmed = true;
            }

            await _context.SaveChangesAsync();
            await _axiCoreContext.SaveChangesAsync();

            return Ok(new
            {
                message = "Password reset complete. Please login with your new password."
            });
        }
        catch (Exception ex)
        {
            trace.Exception(ex);
            throw;
        }
    }

    private static bool IsActiveAccess(string? status)
    {
        return status == AxiCoreProductAccessStatuses.Active ||
            status == AxiCoreProductAccessStatuses.Trial;
    }
}
