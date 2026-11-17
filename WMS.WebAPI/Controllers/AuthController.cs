
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

using WMS.Core.Identity;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IConfiguration _configuration;
    private readonly ApplicationDbContext _context;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        SignInManager<ApplicationUser> signInManager,
        IConfiguration configuration,
        ApplicationDbContext context)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _signInManager = signInManager;
        _configuration = configuration;
        _context = context;
    }

    // Generate a secure random refresh token.
    private string GenerateRefreshToken()
    {
        byte[] randomBytes = RandomNumberGenerator.GetBytes(64);

        return Convert.ToBase64String(randomBytes);
    }

    // Hash the refresh token before storing it.
    private string HashRefreshToken(string refreshToken)
    {
        byte[] bytes = SHA256.HashData(
            Encoding.UTF8.GetBytes(refreshToken));

        return Convert.ToHexString(bytes);
    }

    // REGISTER - Create the first administrator account.
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        if (await _userManager.Users.AnyAsync())
        {
            return Conflict(new
            {
                message = "The administrator account has already been created."
            });
        }

        string phoneNumber = request.PhoneNumber.Trim();

        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            UserName = phoneNumber,
            PhoneNumber = phoneNumber
        };

        var result = await _userManager.CreateAsync(
            user,
            request.Password);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(error => error.Description)
            });
        }

        // Create Admin role if it does not exist.
        if (!await _roleManager.RoleExistsAsync("Admin"))
        {
            var role = new ApplicationRole
            {
                Name = "Admin"
            };

            var roleResult = await _roleManager.CreateAsync(role);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                return BadRequest(new
                {
                    errors = roleResult.Errors.Select(error => error.Description)
                });
            }
        }

        // Assign Admin role to the first user.
        var assignmentResult = await _userManager.AddToRoleAsync(
            user,
            "Admin");

        if (!assignmentResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            return BadRequest(new
            {
                errors = assignmentResult.Errors.Select(error => error.Description)
            });
        }

        return Ok(new
        {
            message = "Administrator account created successfully.",
            userId = user.Id,
            fullName = user.FullName,
            phoneNumber = user.PhoneNumber
        });
    }

    // LOGIN - Sign in using phone number and password.
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        string phoneNumber = request.PhoneNumber.Trim();

        var user = await _userManager.FindByNameAsync(phoneNumber);

        if (user == null)
        {
            return Unauthorized(new
            {
                message = "Invalid phone number or password."
            });
        }

        var result = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return Unauthorized(new
            {
                message = "Invalid phone number or password."
            });
        }

        // Read JWT settings.
        var key = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("JWT Key is missing.");

        var issuer = _configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException("JWT Issuer is missing.");

        var audience = _configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException("JWT Audience is missing.");

        int duration = _configuration.GetValue<int>(
            "Jwt:DurationInMinutes");

        if (duration <= 0)
        {
            return StatusCode(500, new
            {
                message = "JWT duration is missing or invalid."
            });
        }

        // Get user's roles.
        var roles = await _userManager.GetRolesAsync(user);

        // Create user claims.
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.MobilePhone, user.PhoneNumber ?? "")
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        // Create access token.
        var securityKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(key));

        var credentials = new SigningCredentials(
            securityKey,
            SecurityAlgorithms.HmacSha256);

        var expiresAt = DateTime.UtcNow.AddMinutes(duration);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        string tokenString = new JwtSecurityTokenHandler()
            .WriteToken(token);

        // Read refresh token duration.
        int refreshTokenDays = _configuration.GetValue<int>(
            "RefreshToken:DurationInDays");

        if (refreshTokenDays <= 0)
        {
            return StatusCode(500, new
            {
                message = "Refresh token duration is missing or invalid."
            });
        }

        DateTime refreshTokenExpiresAt =
            DateTime.UtcNow.AddDays(refreshTokenDays);

        // Generate refresh token.
        string refreshToken = GenerateRefreshToken();

        // Store only the refresh token hash.
        var refreshTokenRecord = new RefreshToken
        {
            RefreshTokenId = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = HashRefreshToken(refreshToken),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = refreshTokenExpiresAt
        };

        _context.RefreshTokens.Add(refreshTokenRecord);

        await _context.SaveChangesAsync();

        // Return both tokens.
        return Ok(new AuthResponse
        {
            UserId = user.Id.ToString(),
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber ?? "",
            Token = tokenString,
            ExpiresAt = expiresAt,
            RefreshToken = refreshToken,
            RefreshTokenExpiresAt = refreshTokenExpiresAt
        });
    }

    // GET CURRENT USER - Requires a valid JWT token.
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser()
    {
        string? userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            return NotFound(new
            {
                message = "User not found."
            });
        }

        return Ok(new
        {
            userId = user.Id,
            fullName = user.FullName,
            phoneNumber = user.PhoneNumber,
            roles = await _userManager.GetRolesAsync(user)
        });
    }

    // CHANGE PASSWORD - Requires a valid JWT token.
    [Authorize]
    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return Unauthorized();
        }

        var result = await _userManager.ChangePasswordAsync(
            user,
            request.CurrentPassword,
            request.NewPassword);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(error => error.Description)
            });
        }

        return Ok(new
        {
            message = "Password changed successfully."
        });
    }

    // LOGOUT - Revoke the refresh token.
    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshTokenRequest request)
    {
        string tokenHash = HashRefreshToken(request.RefreshToken);

        var refreshToken = await _context.RefreshTokens
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash);

        if (refreshToken != null && refreshToken.IsActive)
        {
            refreshToken.RevokedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }

        return Ok(new
        {
            message = "Logged out successfully."
        });
    }

}
