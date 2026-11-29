using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class CreateAdminRequest
{
    [Required, MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, Phone, MaxLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required, MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required, Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class AdminAccountCreationResult
{
    public bool Succeeded { get; init; }
    public bool BootstrapAlreadyCompleted { get; init; }
    public string? UserId { get; init; }
    public string? FullName { get; init; }
    public string? Email { get; init; }
    public string? PhoneNumber { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}

public class AdminAccountOperationResult
{
    public bool Succeeded { get; init; }
    public bool LastUsableAdmin { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}
