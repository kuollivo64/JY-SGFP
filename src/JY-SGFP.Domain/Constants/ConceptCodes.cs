namespace JY_SGFP.Domain.Constants;

public static class ConceptCodes
{
    public static class Currency
    {
        public const short Prefix = 1;

        public const short Bob = 1;

        public const short Usd = 2;
    }

    public static class TransactionType
    {
        public const short Prefix = 3;

        public const short Income = 1;

        public const short Expense = 2;
    }

    public static class DeletionMark
    {
        public const short Active = 0;

        public const short Deleted = 9;
    }
}