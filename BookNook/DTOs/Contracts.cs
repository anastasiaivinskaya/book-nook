using BookNook.Domain;
using System.ComponentModel.DataAnnotations;

namespace BookNook.DTOs;

public sealed class RegisterRequestDto
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(6), MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Reader;
    public bool IsLibraryCardVerified { get; set; }
}

public sealed class LoginRequestDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public sealed class AuthResponseDto
{
    public Guid UserId { get; set; }
    public string Token { get; set; } = string.Empty;
}

public sealed class ResourceCreateDto
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    public ResourceType Type { get; set; }
}

public sealed class ResourceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ResourceType Type { get; set; }
    public int MaxDurationHours { get; set; }
    public bool RequiresLibraryCard { get; set; }
}

public sealed class BookingRequestDto
{
    [Required]
    public Guid ResourceId { get; set; }

    [Required]
    public DateTime StartUtc { get; set; }

    [Required]
    public DateTime EndUtc { get; set; }

    [MaxLength(300)]
    public string? Purpose { get; set; }

    [Range(0, 12)]
    public int RecurringWeeks { get; set; } = 0;
}

public sealed class BookingUpdateDto
{
    [Required]
    public DateTime StartUtc { get; set; }

    [Required]
    public DateTime EndUtc { get; set; }

    [MaxLength(300)]
    public string? Purpose { get; set; }
}

public sealed class BookingResponseDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid ResourceId { get; set; }
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public bool IsRecurring { get; set; }
    public string? Purpose { get; set; }
    public BookingStatus Status { get; set; }
}
