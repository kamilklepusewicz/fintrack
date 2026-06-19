using System.ComponentModel.DataAnnotations;

namespace backend.DTOs;

public class CreateTransactionDto
{
    [Required(ErrorMessage = "Konto jest wymagane.")]
    public int AccountId { get; set; }

    [Required(ErrorMessage = "Kategoria jest wymagana.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Typ transakcji jest wymagany.")]
    [RegularExpression("Przychód|Wydatek", ErrorMessage = "Typ transakcji musi być Przychód albo Wydatek.")]
    public string Type { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue, ErrorMessage = "Kwota musi być większa od 0.")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Waluta jest wymagana.")]
    [RegularExpression("PLN|EUR|USD|GBP|CHF", ErrorMessage = "Dozwolone waluty: PLN, EUR, USD, GBP, CHF.")]
    public string CurrencyCode { get; set; } = "PLN";

    [Required(ErrorMessage = "Data jest wymagana.")]
    public DateTime Date { get; set; }

    [MaxLength(250, ErrorMessage = "Opis może mieć maksymalnie 250 znaków.")]
    public string? Description { get; set; }
}