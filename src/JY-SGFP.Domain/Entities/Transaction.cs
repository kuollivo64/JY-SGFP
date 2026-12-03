namespace JY_SGFP.Domain.Entities;

public sealed class Transaction
{
    public long Id { get; private set; }

    public long PersonId { get; private set; }

    public decimal Amount { get; private set; }

    public short Currency { get; private set; }

    public short TransactionType { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public string Origin { get; private set; } = string.Empty;

    public short DeletionMark { get; private set; }

    public DateOnly ReceivedDate { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    private Transaction()
    {
    }

    public Transaction(
        long personId,
        decimal amount,
        short currency,
        short transactionType,
        string description,
        string origin,
        DateOnly receivedDate)
    {
        if (amount <= 0)
        {
            throw new ArgumentException(
                "El monto debe ser mayor a cero.",
                nameof(amount));
        }

        PersonId = personId;
        Amount = amount;
        Currency = currency;
        TransactionType = transactionType;
        Description = description;
        Origin = origin;
        ReceivedDate = receivedDate;

        DeletionMark = 0;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = null;
    }
}