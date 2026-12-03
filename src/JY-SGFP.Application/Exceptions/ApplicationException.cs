namespace JY_SGFP.Application.Exceptions;

public enum ApplicationExceptionCategory
{
    NotFound,
    Validation,
    BusinessRule,
    Infrastructure
}

public class ApplicationException : Exception
{
    public string Code { get; }

    public ApplicationExceptionCategory Category { get; }

    public ApplicationException(
        string code,
        string message,
        ApplicationExceptionCategory category)
        : base(message)
    {
        Code = code;
        Category = category;
    }
}