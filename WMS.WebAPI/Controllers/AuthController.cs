
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Data;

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
        return Convert.ToBase64String(
            RandomNumberGenerator.GetBytes(64));
    }

    // Store only the SHA-256 hash of a refresh token.
    private string HashRefreshToken(string refreshToken)
    {
        byte[] bytes = SHA256.HashData(
            Encoding.UTF8.GetBytes(refreshToken));

        return Convert.ToHexString(bytes);
    }

    // Generate a JWT access token.
    private async Task<(string Token, DateTime ExpiresAt)>
        GenerateAccessToken(ApplicationUser user)
    {
        string key = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("JWT Key is missing.");

        string issuer = _configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException("JWT Issuer is missing.");

        string audience = _configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException("JWT Audience is missing.");

        int duration = _configuration.GetValue<int>(
            "Jwt:DurationInMinutes");

        if (duration <= 0)
        {
            throw new InvalidOperationException(
                "JWT duration is missing or invalid.");
        }

        var roles = await _userManager.GetRolesAsync(user);

        // Claims contain information about the authenticated user.
        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                user.Id.ToString()),

            new Claim(
                ClaimTypes.Name,
                user.FullName),

            new Claim(
                ClaimTypes.MobilePhone,
                user.PhoneNumber ?? ""),

            // Security Stamp: helps invalidate old access tokens.
            new Claim(
                "security_stamp",
                user.SecurityStamp ?? "")
        };

        // Add the user's roles to the JWT.
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var securityKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(key));

        var credentials = new SigningCredentials(
            securityKey,
            SecurityAlgorithms.HmacSha256);

        DateTime expiresAt = DateTime.UtcNow.AddMinutes(duration);

        var jwt = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        string token = new JwtSecurityTokenHandler()
            .WriteToken(jwt);

        return (token, expiresAt);
    }

    // Generate and save a refresh token.
    private async Task<(string Token, DateTime ExpiresAt)>
        CreateRefreshToken(Guid userId)
    {
        int days = _configuration.GetValue<int>(
            "RefreshToken:DurationInDays");

        if (days <= 0)
        {
            throw new InvalidOperationException(
                "Refresh token duration is missing or invalid.");
        }

        string refreshToken = GenerateRefreshToken();

        DateTime expiresAt = DateTime.UtcNow.AddDays(days);

        var record = new RefreshToken
        {
            RefreshTokenId = Guid.NewGuid(),
            UserId = userId,
            TokenHash = HashRefreshToken(refreshToken),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt
        };

        _context.RefreshTokens.Add(record);

        return (refreshToken, expiresAt);
    }

    // Revoke all refresh tokens belonging to a user.
    private async Task RevokeAllRefreshTokens(Guid userId)
    {
        var tokens = await _context.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ToListAsync();

        foreach (var token in tokens)
        {
            token.RevokedAt = DateTime.UtcNow;
        }
    }

    // REGISTER - Create the first administrator.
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
                errors = result.Errors.Select(x => x.Description)
            });
        }

        if (!await _roleManager.RoleExistsAsync("Admin"))
        {
            var roleResult = await _roleManager.CreateAsync(
                new ApplicationRole { Name = "Admin" });

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                return BadRequest(new
                {
                    errors = roleResult.Errors.Select(x => x.Description)
                });
            }
        }

        var assignmentResult = await _userManager.AddToRoleAsync(
            user,
            "Admin");

        if (!assignmentResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            return BadRequest(new
            {
                errors = assignmentResult.Errors.Select(x => x.Description)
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

    // LOGIN - Login using phone number and password.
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

        var access = await GenerateAccessToken(user);

        var refresh = await CreateRefreshToken(user.Id);

        await _context.SaveChangesAsync();

        return Ok(new AuthResponse
        {
            UserId = user.Id.ToString(),
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber ?? "",
            Token = access.Token,
            ExpiresAt = access.ExpiresAt,
            RefreshToken = refresh.Token,
            RefreshTokenExpiresAt = refresh.ExpiresAt
        });
    }

    // REFRESH TOKEN - Rotate the refresh token.
    [AllowAnonymous]
    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken(
        RefreshTokenRequest request)
    {
        string tokenHash = HashRefreshToken(request.RefreshToken);

        // Serializable transaction helps prevent concurrent token rotation.
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var oldToken = await _context.RefreshTokens
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash);

        if (oldToken == null)
        {
            return Unauthorized(new
            {
                message = "Invalid refresh token."
            });
        }

        // Detect reuse of an already revoked refresh token.
        if (oldToken.IsRevoked)
        {
            await RevokeAllRefreshTokens(oldToken.UserId);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Unauthorized(new
            {
                message = "Refresh token reuse detected. Please log in again."
            });
        }

        if (oldToken.IsExpired)
        {
            return Unauthorized(new
            {
                message = "Refresh token has expired. Please log in again."
            });
        }

        var user = await _userManager.FindByIdAsync(
            oldToken.UserId.ToString());

        if (user == null)
        {
            return Unauthorized(new
            {
                message = "User not found."
            });
        }

        var access = await GenerateAccessToken(user);

        var refresh = await CreateRefreshToken(user.Id);

        // Revoke the old refresh token.
        oldToken.RevokedAt = DateTime.UtcNow;

        oldToken.ReplacedByTokenHash =
            HashRefreshToken(refresh.Token);

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return Ok(new AuthResponse
        {
            UserId = user.Id.ToString(),
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber ?? "",
            Token = access.Token,
            ExpiresAt = access.ExpiresAt,
            RefreshToken = refresh.Token,
            RefreshTokenExpiresAt = refresh.ExpiresAt
        });
    }

    // LOGOUT - Revoke the supplied refresh token.
    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        RefreshTokenRequest request)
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

    // GET CURRENT USER.
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return Unauthorized();
        }

        return Ok(new
        {
            userId = user.Id,
            fullName = user.FullName,
            phoneNumber = user.PhoneNumber,
            roles = await _userManager.GetRolesAsync(user)
        });
    }

    // CHANGE PASSWORD - Revoke all refresh tokens.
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
                errors = result.Errors.Select(x => x.Description)
            });
        }

        await RevokeAllRefreshTokens(user.Id);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Password changed successfully. Please log in again."
        });
    }

    // DELETE ACCOUNT - Permanently delete the administrator.
    [Authorize]
    [HttpDelete("delete-account")]
    public async Task<IActionResult> DeleteAccount(
        DeleteAccountRequest request)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return Unauthorized();
        }

        // Verify the current password.
        bool passwordValid = await _userManager.CheckPasswordAsync(
            user,
            request.Password);

        if (!passwordValid)
        {
            return BadRequest(new
            {
                message = "Incorrect password."
            });
        }

        // Remove all refresh tokens first.
        var refreshTokens = await _context.RefreshTokens
            .Where(x => x.UserId == user.Id)
            .ToListAsync();

        _context.RefreshTokens.RemoveRange(refreshTokens);

        await _context.SaveChangesAsync();

        // Delete the Identity account.
        var result = await _userManager.DeleteAsync(user);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                errors = result.Errors.Select(x => x.Description)
            });
        }

        return Ok(new
        {
            message = "Administrator account deleted successfully."
        });
    }
}
