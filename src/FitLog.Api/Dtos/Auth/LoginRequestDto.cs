using System.ComponentModel.DataAnnotations;

namespace FitLog.Api.Dtos.Auth;

public class LoginRequestDto
{
    [Required]
    [MaxLength(254)]
    public string Identifier { get; set; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}