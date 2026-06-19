using System.ComponentModel.DataAnnotations;

namespace backend.DTOs;

public class CreateAccountDto
{
    [Required(ErrorMessage = "Nazwa konta jest wymagana.")]
    [MaxLength(100, ErrorMessage = "Nazwa konta może mieć maksymalnie 100 znaków.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Waluta jest wymagana.")]
    [RegularExpression("PLN|EUR|USD|GBP|CHF", ErrorMessage = "Dozwolone waluty: PLN, EUR, USD, GBP, CHF.")]
    public string CurrencyCode { get; set; } = "PLN";

    [Range(0, double.MaxValue, ErrorMessage = "Saldo początkowe nie może być ujemne.")]
    public decimal InitialBalance { get; set; }

    [Required(ErrorMessage = "Typ konta jest wymagany.")]
    [MaxLength(50, ErrorMessage = "Typ konta może mieć maksymalnie 50 znaków.")]
    public string Type { get; set; } = string.Empty;
}