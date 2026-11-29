using WMS.Core.DTOs;
using WMS.Core.Identity;

namespace WMS.Core.Interfaces.Services;

public interface IAdminAccountService
{
    Task<AdminAccountCreationResult> RegisterFirstAdminAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);

    Task<AdminAccountCreationResult> CreateAdminAsync(
        CreateAdminRequest request,
        CancellationToken cancellationToken = default);

    Task<TResult> ExecuteSignInWithLastAdminProtectionAsync<TResult>(
        ApplicationUser user,
        Func<bool, Task<TResult>> passwordSignIn,
        CancellationToken cancellationToken = default);

    Task<AdminAccountOperationResult> DeleteAdminAccountAsync(
        ApplicationUser user,
        CancellationToken cancellationToken = default);
}
