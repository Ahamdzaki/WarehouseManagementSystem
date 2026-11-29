using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using WMS.Core.DTOs;
using WMS.Core.Identity;
using WMS.Core.Interfaces.Services;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Services;

public sealed class AdminAccountService : IAdminAccountService
{
    private const string AdminRole = "Admin";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AdminAccountService> _logger;

    public AdminAccountService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        ApplicationDbContext context,
        ILogger<AdminAccountService> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
        _logger = logger;
    }

    public async Task<AdminAccountCreationResult> RegisterFirstAdminAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        if (await IsBootstrapClosedAsync())
        {
            return new AdminAccountCreationResult
            {
                BootstrapAlreadyCompleted = true
            };
        }

        var roleResult = await EnsureAdminRoleAsync();
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Failure(roleResult.Errors);
        }

        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            UserName = request.PhoneNumber.Trim(),
            PhoneNumber = request.PhoneNumber.Trim()
        };

        var userResult = await _userManager.CreateAsync(user, request.Password);
        if (!userResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            LogIdentityFailure("Initial Admin account creation", userResult);
            return Failure(userResult.Errors);
        }

        var assignmentResult = await _userManager.AddToRoleAsync(user, AdminRole);
        if (!assignmentResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            LogIdentityFailure("Initial Admin role assignment", assignmentResult);
            return Failure(assignmentResult.Errors);
        }

        await transaction.CommitAsync(cancellationToken);
        return Success(user);
    }

    public async Task<AdminAccountCreationResult> CreateAdminAsync(
        CreateAdminRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var email = request.Email.Trim();
        var phoneNumber = request.PhoneNumber.Trim();

        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Failure(["An account with this email address already exists."]);
        }

        var roleResult = await EnsureAdminRoleAsync();
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Failure(roleResult.Errors);
        }

        var user = new ApplicationUser
        {
            FullName = request.FullName.Trim(),
            Email = email,
            UserName = phoneNumber,
            PhoneNumber = phoneNumber
        };

        var userResult = await _userManager.CreateAsync(user, request.Password);
        if (!userResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            LogIdentityFailure("Admin account creation", userResult);
            return Failure(userResult.Errors);
        }

        var assignmentResult = await _userManager.AddToRoleAsync(user, AdminRole);
        if (!assignmentResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            LogIdentityFailure("Admin role assignment", assignmentResult);
            return Failure(assignmentResult.Errors);
        }

        await transaction.CommitAsync(cancellationToken);
        return Success(user);
    }

    public async Task<TResult> ExecuteSignInWithLastAdminProtectionAsync<TResult>(
        ApplicationUser user,
        Func<bool, Task<TResult>> passwordSignIn,
        CancellationToken cancellationToken = default)
    {
        if (!await _userManager.IsInRoleAsync(user, AdminRole))
        {
            return await passwordSignIn(true);
        }

        await using var transaction =
            await BeginAdminManagementTransactionAsync(cancellationToken);

        var usableAdminCount = await GetUsableAdminCountAsync();
        var lockoutOnFailure = usableAdminCount > 1;

        // Serialize Admin failed-login lockouts with account deletion so two
        // simultaneous operations cannot remove the final usable Admin.
        var result = await passwordSignIn(lockoutOnFailure);

        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<AdminAccountOperationResult> DeleteAdminAccountAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await BeginAdminManagementTransactionAsync(cancellationToken);

        if (!await _userManager.IsInRoleAsync(user, AdminRole) ||
            await GetUsableAdminCountAsync() <= 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new AdminAccountOperationResult
            {
                LastUsableAdmin = true
            };
        }

        var refreshTokens = await _context.RefreshTokens
            .Where(token => token.UserId == user.Id)
            .ToListAsync(cancellationToken);

        _context.RefreshTokens.RemoveRange(refreshTokens);
        await _context.SaveChangesAsync(cancellationToken);

        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            LogIdentityFailure("Admin account deletion", result);
            return new AdminAccountOperationResult
            {
                Errors = result.Errors.Select(error => error.Description).ToArray()
            };
        }

        await transaction.CommitAsync(cancellationToken);
        return new AdminAccountOperationResult { Succeeded = true };
    }

    private async Task<int> GetUsableAdminCountAsync()
    {
        if (!await _roleManager.RoleExistsAsync(AdminRole))
            return 0;

        var admins = await _userManager.GetUsersInRoleAsync(AdminRole);
        var usableAdminCount = 0;

        foreach (var admin in admins)
        {
            if (!await _userManager.IsLockedOutAsync(admin))
                usableAdminCount++;
        }

        return usableAdminCount;
    }

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction>
        BeginAdminManagementTransactionAsync(CancellationToken cancellationToken)
    {
        var transaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        try
        {
            // A transaction-owned SQL Server application lock serializes admin
            // account operations across requests and API instances without schema changes.
            await _context.Database.ExecuteSqlRawAsync(
                """
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock
                    @Resource = N'WMS.AdminAccountManagement',
                    @LockMode = N'Exclusive',
                    @LockOwner = N'Transaction',
                    @LockTimeout = -1;
                IF @result < 0
                    THROW 51000, 'Unable to acquire the administrator management lock.', 1;
                """,
                cancellationToken);

            return transaction;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            await transaction.DisposeAsync();
            throw;
        }
    }

    private async Task<bool> IsBootstrapClosedAsync()
    {
        // The Admin role row is the persistent bootstrap marker. Keep public
        // bootstrap closed even if the last Admin account is later deleted.
        return await _userManager.Users.AnyAsync() ||
            await _roleManager.RoleExistsAsync(AdminRole);
    }

    private async Task<IdentityResult> EnsureAdminRoleAsync()
    {
        if (await _roleManager.RoleExistsAsync(AdminRole))
            return IdentityResult.Success;

        return await _roleManager.CreateAsync(
            new ApplicationRole { Name = AdminRole });
    }

    private void LogIdentityFailure(string operation, IdentityResult result)
    {
        _logger.LogWarning(
            "{Operation} failed validation. Identity error codes: {ErrorCodes}",
            operation,
            string.Join(", ", result.Errors.Select(error => error.Code)));
    }

    private static AdminAccountCreationResult Success(ApplicationUser user)
    {
        return new AdminAccountCreationResult
        {
            Succeeded = true,
            UserId = user.Id.ToString(),
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber
        };
    }

    private static AdminAccountCreationResult Failure(
        IEnumerable<IdentityError> errors)
    {
        return Failure(errors.Select(error => error.Description));
    }

    private static AdminAccountCreationResult Failure(
        IEnumerable<string> errors)
    {
        return new AdminAccountCreationResult
        {
            Errors = errors.ToArray()
        };
    }
}
