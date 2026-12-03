using System.ComponentModel.DataAnnotations;

namespace JY_SGFP.Application.DTOs.Incomes;

public sealed class CreateIncomeRequest
{
    [Range(
        typeof(long),
        "1",
        "9223372036854775807",
        ErrorMessage = "El código de persona no es válido.")]
    public long PersonId { get; init; }

    [Range(
        typeof(decimal),
        "0.00001",
        "999999999.99999",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "El monto debe ser positivo y estar dentro del rango permitido.")]
    public decimal Amount { get; init; }

    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [StringLength(100)]
    public string Description { get; init; } = string.Empty;

    [Required(ErrorMessage = "La fecha del ingreso es obligatoria.")]
    public DateOnly? ReceivedDate { get; init; }

    [Required(ErrorMessage = "El origen del ingreso es obligatorio.")]
    [StringLength(100)]
    public string Origin { get; init; } = string.Empty;

    [Required(ErrorMessage = "La moneda es obligatoria.")]
    public short? Currency { get; init; }
}