using System.ComponentModel.DataAnnotations;

namespace Isdlc.Application.WorkItems.Dtos;

public record LabelDto(int Id, string Name, string Color, bool IsActive);

/// <summary>POST /labels.</summary>
public record CreateLabelDto
{
    [Required(ErrorMessage = "Etiket adı zorunludur.")]
    [MaxLength(50, ErrorMessage = "Etiket adı en fazla 50 karakter olabilir.")]
    public string? Name { get; init; }

    [Required(ErrorMessage = "Renk seçilmelidir.")]
    [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Renk #RRGGBB biçiminde olmalıdır.")]
    public string? Color { get; init; }
}

/// <summary>PUT /labels/{id} — the create fields plus whether the label is active.</summary>
public record UpdateLabelDto : CreateLabelDto
{
    [Required(ErrorMessage = "Aktiflik belirtilmelidir.")]
    public bool? IsActive { get; init; }
}
