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


    /// <summary>
    /// Initializes a new instance of AuthController.
    /// </summary>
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
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequestDto request)
    {
        using var trace = FunctionTrace.Enter(_logger, nameof(AuthController), nameof(Login));
        try
        {
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var user = await _axiCoreContext.Users
                .FirstOrDefaultAsync(x => x.Email.ToLower() == normalizedEmail);

            if (user == null)
            {
                Console.WriteLine("Invalid email or password");
                return Unauthorized("Invalid email or password");
            }

            var roleName = await GetAxiPlusRoleAsync(user.Id);

            if (string.IsNullOrWhiteSpace(roleName))
            {
                return Unauthorized("Invalid email or password");
            }

            var validPassword = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);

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

            if (roleName == "Student")
            {
                var access = await _axiCoreContext.UserProductAccess
                    .FirstOrDefaultAsync(
                        x => x.UserId == user.Id &&
                            x.ProductCode == AxiCoreProductCodes.AxiPlus);

                if (!IsActiveAccess(access?.Status) || access?.ExpiresAt <= DateTime.UtcNow)
                {
                    return Unauthorized(
                        "Your current plan does not include AxiPlus training. Please upgrade to access tracks, batches, lessons, and mentor support.");
                }

                if (user.MustResetPassword)
                {
                    return Ok(new LoginResponseDto
                    {
                        FullName = user.FullName,
                        Email = user.Email,
                        Role = roleName,
                        MustResetPassword = true
                    });
                }

                Console.WriteLine("valid Student");
                var billing = await _context.StudentBillingAccounts
                    .Include(x => x.Student)
                    .FirstOrDefaultAsync(x => x.Student.UserId == user.Id);

                if (billing != null &&
                    DateTime.UtcNow > billing.GraceEndsAt)
                {
                    billing.Status = BillingStatus.Locked;
                    await _context.SaveChangesAsync();

                    return Unauthorized(
                        "Payment window expired. Please complete payment to continue.");
                }
            }

            user.LastLoginAt = DateTime.UtcNow;
            await _axiCoreContext.SaveChangesAsync();

            var token = _jwtService.GenerateToken(
                user.Id,
                user.FullName,
                user.Email,
                roleName);

            var response = new LoginResponseDto
            {
                Token = token,
                FullName = user.FullName,
                Role = roleName,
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
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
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
            var user = await _axiCoreContext.Users
                .FirstOrDefaultAsync(x => x.Email.ToLower() == normalizedEmail);

            if (user == null)
            {
                return Unauthorized("Invalid temporary credentials.");
            }

            var passwordValid = BCrypt.Net.BCrypt.Verify(
                request.TemporaryPassword,
                user.PasswordHash);

            if (!passwordValid)
            {
                return Unauthorized("Invalid temporary credentials.");
            }

            var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            user.PasswordHash = passwordHash;
            user.MustResetPassword = false;
            user.EmailConfirmed = true;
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

    /// <summary>
    /// Determines whether is active access for AuthController.
    /// </summary>
    private static bool IsActiveAccess(string? status)
    {
        return status == AxiCoreProductAccessStatuses.Active ||
            status == AxiCoreProductAccessStatuses.Trial;
    }

    /// <summary>
    /// Retrieves axi plus role for AuthController.
    /// </summary>
    private async Task<string?> GetAxiPlusRoleAsync(Guid userId)
    {
        var roles = await _axiCoreContext.UserRoles
            .Include(x => x.Role)
            .Where(x => x.UserId == userId)
            .Select(x => x.Role.Name)
            .ToListAsync();

        return AxiPlusRolePriority
            .FirstOrDefault(role => roles.Contains(role)) ??
            roles.FirstOrDefault();
    }

    private static readonly string[] AxiPlusRolePriority =
    {
        "SuperAdmin",
        "Admin",
        "MainMentor",
        "AssistantMentor",
        "Student",
        "CollegeCoordinator"
    };
}
