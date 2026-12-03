namespace JY_SGFP.Domain.Entities;

public sealed class ExchangeRate
{
    public long Id { get; private set; }

    public short BaseCurrency { get; private set; }

    public short TargetCurrency { get; private set; }

    public decimal Rate { get; private set; }

    public DateOnly Date { get; private set; }

    public short DeletionMark { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    private ExchangeRate()
    {
    }

    public ExchangeRate(
        short baseCurrency,
        short targetCurrency,
        decimal rate,
        DateOnly date)
    {
        if (baseCurrency is not (1 or 2))
        {
            throw new ArgumentException(
                "La moneda origen no es válida.",
                nameof(baseCurrency));
        }

        if (targetCurrency is not (1 or 2))
        {
            throw new ArgumentException(
                "La moneda destino no es válida.",
                nameof(targetCurrency));
        }

        if (baseCurrency == targetCurrency)
        {
            throw new ArgumentException(
                "Las monedas deben ser diferentes.");
        }

        if (rate <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rate),
                "El tipo de cambio debe ser mayor a cero.");
        }

        if (date == default)
        {
            throw new ArgumentException(
                "La fecha de cotización no es válida.",
                nameof(date));
        }

        BaseCurrency = baseCurrency;
        TargetCurrency = targetCurrency;
        Rate = rate;
        Date = date;
        DeletionMark = 0;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = null;
    }
}