namespace JY_SGFP.Domain.Entities;

public sealed class Person
{
    public long Id { get; private set; }

    public string FirstName { get; private set; } = string.Empty;

    public string FirstLastName { get; private set; } = string.Empty;

    public string? SecondLastName { get; private set; }

    public string? MarriedLastName { get; private set; }

    public DateOnly BirthDate { get; private set; }

    public string? Address { get; private set; }

    public short Gender { get; private set; }

    public short DeletionMark { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    private Person()
    {
    }
}