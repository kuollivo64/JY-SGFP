namespace JY_SGFP.Application.DTOs.Incomes;

public sealed record IncomeDto(
    long Id,
    long PersonId,
    decimal Amount,
    string Description,
    DateOnly ReceivedDate,
    string Origin,
    short Currency);