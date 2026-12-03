namespace JY_SGFP.Application.DTOs.Transactions;

public sealed record TransactionHistoryDto(
    long Id,
    long PersonId,
    decimal Amount,
    string Description,
    DateOnly ReceivedDate,
    string Origin,
    short Currency,
    string CurrencyDescription,
    short TransactionType,
    string TransactionTypeDescription,
    DateTimeOffset CreatedAt);