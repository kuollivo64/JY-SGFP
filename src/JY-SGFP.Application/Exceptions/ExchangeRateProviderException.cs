namespace JY_SGFP.Application.Exceptions;

public sealed class ExchangeRateProviderException(
    string message,
    Exception? innerException = null)
    : Exception(message, innerException);