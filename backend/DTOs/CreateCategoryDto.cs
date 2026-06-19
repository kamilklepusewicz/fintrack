using System.ComponentModel.DataAnnotations;

namespace backend.DTOs;

public class CreateCategoryDto
{
    [Required(ErrorMessage = "Nazwa kategorii jest wymagana.")]
    [MaxLength(100, ErrorMessage = "Nazwa kategorii może mieć maksymalnie 100 znaków.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Typ kategorii jest wymagany.")]
    [RegularExpression("Przychód|Wydatek", ErrorMessage = "Typ kategorii musi być Przychód albo Wydatek.")]
    public string Type { get; set; } = string.Empty;
}