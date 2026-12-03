using JY_SGFP.Application.DTOs.ExchangeRates;
using JY_SGFP.Application.Exceptions;
using JY_SGFP.Application.Ports;
using JY_SGFP.Application.Services;
using JY_SGFP.Domain.Constants;
using JY_SGFP.Domain.Entities;
using NSubstitute;

using AppException =
    JY_SGFP.Application.Exceptions.ApplicationException;

namespace JY_SGFP.UnitTests.Services;

public sealed class ExchangeRateServiceTests
{
    [Fact(DisplayName = "UT-CU4-01: Valid external rate is returned")]
    public async Task
        UT_CU4_01_GetCurrentRateAsync_ValidExternalRate_ReturnsProviderResult()
    {
        // Arrange
        var provider = Substitute.For<IExchangeRateProvider>();
        var repository = Substitute.For<IExchangeRateRepository>();
        var timestamp = new DateTimeOffset(
            2025,
            12,
            1,
            15,
            30,
            0,
            TimeSpan.Zero);
        provider
            .GetRateAsync("USD", "BOB", Arg.Any<CancellationToken>())
            .Returns(new ProviderExchangeRateDto(
                "USD",
                "BOB",
                6.92m,
                timestamp));

        var service = new ExchangeRateService(provider, repository);

        // Act
        var result = await service.GetCurrentRateAsync();

        // Assert
        Assert.Equal("USD", result.BaseCurrency);
        Assert.Equal("BOB", result.TargetCurrency);
        Assert.Equal(6.92m, result.Rate);
        Assert.Equal(new DateOnly(2025, 12, 1), result.Date);
        Assert.Equal("EXTERNAL", result.Source);
        Assert.False(result.IsContingency);
        await provider.Received(1).GetRateAsync(
            "USD",
            "BOB",
            Arg.Any<CancellationToken>());
        await repository.DidNotReceive().GetByDateAsync(
            Arg.Any<short>(),
            Arg.Any<short>(),
            Arg.Any<DateOnly>(),
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "UT-CU4-02: Provider failure uses current historical rate")]
    public async Task
        UT_CU4_02_GetCurrentRateAsync_ProviderFails_ReturnsCurrentHistoricalRate()
    {
        // Arrange
        var provider = Substitute.For<IExchangeRateProvider>();
        var repository = Substitute.For<IExchangeRateRepository>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var historicalRate = new ExchangeRate(
            ConceptCodes.Currency.Usd,
            ConceptCodes.Currency.Bob,
            6.91m,
            today);

        provider
            .GetRateAsync("USD", "BOB", Arg.Any<CancellationToken>())
            .Returns(Task.FromException<ProviderExchangeRateDto>(
                new ExchangeRateProviderException(
                    "El proveedor no está disponible.")));
        repository
            .GetByDateAsync(
                ConceptCodes.Currency.Usd,
                ConceptCodes.Currency.Bob,
                today,
                Arg.Any<CancellationToken>())
            .Returns(historicalRate);

        var service = new ExchangeRateService(provider, repository);

        // Act
        var result = await service.GetCurrentRateAsync();

        // Assert
        Assert.Equal("USD", result.BaseCurrency);
        Assert.Equal("BOB", result.TargetCurrency);
        Assert.Equal(6.91m, result.Rate);
        Assert.Equal(today, result.Date);
        Assert.Equal("HISTORY", result.Source);
        Assert.True(result.IsContingency);
        await repository.Received(1).GetByDateAsync(
            ConceptCodes.Currency.Usd,
            ConceptCodes.Currency.Bob,
            today,
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "UT-CU4-03: Provider failure without backup is unavailable")]
    public async Task
        UT_CU4_03_GetCurrentRateAsync_ProviderFailsWithoutBackup_ThrowsUnavailable()
    {
        // Arrange
        var provider = Substitute.For<IExchangeRateProvider>();
        var repository = Substitute.For<IExchangeRateRepository>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        provider
            .GetRateAsync("USD", "BOB", Arg.Any<CancellationToken>())
            .Returns(Task.FromException<ProviderExchangeRateDto>(
                new ExchangeRateProviderException(
                    "El proveedor no está disponible.")));
        repository
            .GetByDateAsync(
                ConceptCodes.Currency.Usd,
                ConceptCodes.Currency.Bob,
                today,
                Arg.Any<CancellationToken>())
            .Returns((ExchangeRate?)null);

        var service = new ExchangeRateService(provider, repository);

        // Act
        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.GetCurrentRateAsync());

        // Assert
        Assert.Equal("EXCHANGE_RATE_UNAVAILABLE", exception.Code);
        Assert.Equal(
            ApplicationExceptionCategory.Infrastructure,
            exception.Category);
        await repository.Received(1).GetByDateAsync(
            ConceptCodes.Currency.Usd,
            ConceptCodes.Currency.Bob,
            today,
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "UT-CU4-04: Zero external rate activates contingency")]
    public async Task
        UT_CU4_04_GetCurrentRateAsync_ZeroExternalRate_UsesContingency()
    {
        // Arrange
        var provider = Substitute.For<IExchangeRateProvider>();
        var repository = Substitute.For<IExchangeRateRepository>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var historicalRate = new ExchangeRate(
            ConceptCodes.Currency.Usd,
            ConceptCodes.Currency.Bob,
            6.90m,
            today);

        provider
            .GetRateAsync("USD", "BOB", Arg.Any<CancellationToken>())
            .Returns(new ProviderExchangeRateDto(
                "USD",
                "BOB",
                0m,
                DateTimeOffset.UtcNow));
        repository
            .GetByDateAsync(
                ConceptCodes.Currency.Usd,
                ConceptCodes.Currency.Bob,
                today,
                Arg.Any<CancellationToken>())
            .Returns(historicalRate);

        var service = new ExchangeRateService(provider, repository);

        // Act
        var result = await service.GetCurrentRateAsync();

        // Assert
        Assert.Equal(6.90m, result.Rate);
        Assert.Equal(today, result.Date);
        Assert.Equal("HISTORY", result.Source);
        Assert.True(result.IsContingency);
        await repository.Received(1).GetByDateAsync(
            ConceptCodes.Currency.Usd,
            ConceptCodes.Currency.Bob,
            today,
            Arg.Any<CancellationToken>());
    }
}
