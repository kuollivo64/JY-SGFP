namespace JY_SGFP.Application.Ports;

public interface IPersonRepository
{
    Task<bool> ExistsAsync(
        long personId,
        CancellationToken cancellationToken = default);
}