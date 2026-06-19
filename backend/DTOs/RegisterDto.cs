using System.ComponentModel.DataAnnotations;

namespace backend.DTOs;

public class RegisterDto
{
    [Required(ErrorMessage = "Email jest wymagany.")]
    [EmailAddress(ErrorMessage = "Nieprawidłowy format adresu email.")]
    [MaxLength(150, ErrorMessage = "Email może mieć maksymalnie 150 znaków.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hasło jest wymagane.")]
    [MinLength(6, ErrorMessage = "Hasło musi mieć minimum 6 znaków.")]
    [MaxLength(100, ErrorMessage = "Hasło może mieć maksymalnie 100 znaków.")]
    public string Password { get; set; } = string.Empty;
}