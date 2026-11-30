using System.ComponentModel.DataAnnotations;

namespace ProjectCore.Presentation.API.Models.Requests;

public sealed class LoginRequest
{
    public Guid? TenantId { get; set; }

    [Required(ErrorMessage = "Username or email is required")]
    public string UserNameOrEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    public string Password { get; set; } = string.Empty;
}
