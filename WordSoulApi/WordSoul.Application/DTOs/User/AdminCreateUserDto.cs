using System.ComponentModel.DataAnnotations;
using WordSoul.Domain.Enums;

namespace WordSoul.Application.DTOs.User;

public sealed class AdminCreateUserDto
{
    [Required, MinLength(3), MaxLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6), MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.User;
    public bool IsActive { get; set; } = true;
    public int XP { get; set; }
    public int AP { get; set; }
    public int HintBalance { get; set; } = 3;
}

public sealed class BulkCreateUsersRequestDto
{
    [Required]
    public List<AdminCreateUserDto> Users { get; set; } = [];

    public bool DryRun { get; set; }
}
