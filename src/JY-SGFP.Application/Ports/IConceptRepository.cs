namespace JY_SGFP.Application.Ports;

public interface IConceptRepository
{
    Task<bool> ExistsAsync(
        short prefix,
        short correlative,
        CancellationToken cancellationToken = default);
}