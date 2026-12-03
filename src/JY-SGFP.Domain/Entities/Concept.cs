namespace JY_SGFP.Domain.Entities;

public sealed class Concept
{
    public short Prefix { get; private set; }

    public short Correlative { get; private set; }

    public short NumericValue { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public short DeletionMark { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    private Concept()
    {
    }
}