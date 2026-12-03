using JY_SGFP.Application.DTOs.ExchangeRates;
using JY_SGFP.Application.DTOs.Reports;
using JY_SGFP.Application.Exceptions;
using JY_SGFP.Application.Ports;
using JY_SGFP.Application.Services;
using JY_SGFP.Domain.Constants;
using JY_SGFP.Domain.Entities;
using NSubstitute;

using AppException =
    JY_SGFP.Application.Exceptions.ApplicationException;

namespace JY_SGFP.UnitTests.Services;

public sealed class BalanceReportServiceTests
{
    [Fact(DisplayName = "UT-CU5-01: December balance is consolidated in BOB")]
    public async Task
        UT_CU5_01_GetBalanceAsync_TargetBob_ReturnsConsolidatedBalance()
    {
        // Arrange
        const long carlaId = 30;
        var startDate = new DateOnly(2025, 12, 1);
        var endDate = new DateOnly(2025, 12, 31);
        var providerTimestamp = new DateTimeOffset(
            2025,
            12,
            31,
            12,
            0,
            0,
            TimeSpan.Zero);
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var exchangeRateProvider = Substitute.For<IExchangeRateProvider>();
        var exchangeRateRepository = Substitute.For<IExchangeRateRepository>();
        var cancellationToken = new CancellationTokenSource().Token;
        IReadOnlyList<CurrencyTotalDto> totals =
        [
            new(ConceptCodes.Currency.Bob, 5000m),
            new(ConceptCodes.Currency.Usd, 100m)
        ];

        personRepository
            .ExistsAsync(carlaId, cancellationToken)
            .Returns(true);
        conceptRepository
            .ExistsAsync(
                ConceptCodes.Currency.Prefix,
                ConceptCodes.Currency.Bob,
                cancellationToken)
            .Returns(true);
        transactionRepository
            .GetIncomeTotalsAsync(
                carlaId,
                startDate,
                endDate,
                cancellationToken)
            .Returns(totals);
        exchangeRateProvider
            .GetRateAsync("USD", "BOB", cancellationToken)
            .Returns(new ProviderExchangeRateDto(
                "USD",
                "BOB",
                6.92m,
                providerTimestamp));

        var exchangeRateService = new ExchangeRateService(
            exchangeRateProvider,
            exchangeRateRepository);
        var service = new BalanceReportService(
            personRepository,
            conceptRepository,
            transactionRepository,
            exchangeRateService);

        // Act
        var result = await service.GetBalanceAsync(
            carlaId,
            startDate,
            endDate,
            ConceptCodes.Currency.Bob,
            cancellationToken);

        // Assert
        Assert.Equal(carlaId, result.PersonId);
        Assert.Equal(startDate, result.StartDate);
        Assert.Equal(endDate, result.EndDate);
        Assert.Equal(ConceptCodes.Currency.Bob, result.Currency);
        Assert.Equal("Bolivianos", result.CurrencyDescription);
        Assert.Equal(5000m, result.TotalBob);
        Assert.Equal(100m, result.TotalUsd);
        Assert.Equal(692m, result.ConvertedAmount);
        Assert.Equal(5692m, result.TotalBalance);
        Assert.Equal(6.92m, result.ExchangeRate);
        Assert.Equal(new DateOnly(2025, 12, 31), result.ExchangeRateDate);
        Assert.Equal("EXTERNAL", result.ExchangeRateSource);
        Assert.False(result.IsContingency);
        await transactionRepository.Received(1).GetIncomeTotalsAsync(
            carlaId,
            startDate,
            endDate,
            cancellationToken);
        await exchangeRateProvider.Received(1).GetRateAsync(
            "USD",
            "BOB",
            cancellationToken);
    }

    [Fact(DisplayName = "UT-CU5-02: Quarterly balance is consolidated in USD")]
    public async Task
        UT_CU5_02_GetBalanceAsync_TargetUsd_ReturnsConsolidatedBalance()
    {
        // Arrange
        const long robertoId = 31;
        var startDate = new DateOnly(2025, 10, 1);
        var endDate = new DateOnly(2025, 12, 31);
        var providerTimestamp = new DateTimeOffset(
            2025,
            12,
            31,
            12,
            0,
            0,
            TimeSpan.Zero);
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var exchangeRateProvider = Substitute.For<IExchangeRateProvider>();
        var exchangeRateRepository = Substitute.For<IExchangeRateRepository>();
        IReadOnlyList<CurrencyTotalDto> totals =
        [
            new(ConceptCodes.Currency.Bob, 6920m),
            new(ConceptCodes.Currency.Usd, 350m)
        ];

        personRepository
            .ExistsAsync(robertoId, Arg.Any<CancellationToken>())
            .Returns(true);
        conceptRepository
            .ExistsAsync(
                ConceptCodes.Currency.Prefix,
                ConceptCodes.Currency.Usd,
                Arg.Any<CancellationToken>())
            .Returns(true);
        transactionRepository
            .GetIncomeTotalsAsync(
                robertoId,
                startDate,
                endDate,
                Arg.Any<CancellationToken>())
            .Returns(totals);
        exchangeRateProvider
            .GetRateAsync("USD", "BOB", Arg.Any<CancellationToken>())
            .Returns(new ProviderExchangeRateDto(
                "USD",
                "BOB",
                6.92m,
                providerTimestamp));

        var exchangeRateService = new ExchangeRateService(
            exchangeRateProvider,
            exchangeRateRepository);
        var service = new BalanceReportService(
            personRepository,
            conceptRepository,
            transactionRepository,
            exchangeRateService);

        // Act
        var result = await service.GetBalanceAsync(
            robertoId,
            startDate,
            endDate,
            ConceptCodes.Currency.Usd);

        // Assert
        Assert.Equal(robertoId, result.PersonId);
        Assert.Equal(startDate, result.StartDate);
        Assert.Equal(endDate, result.EndDate);
        Assert.Equal(ConceptCodes.Currency.Usd, result.Currency);
        Assert.Equal("Dólares", result.CurrencyDescription);
        Assert.Equal(6920m, result.TotalBob);
        Assert.Equal(350m, result.TotalUsd);
        Assert.Equal(1000m, result.ConvertedAmount);
        Assert.Equal(1350m, result.TotalBalance);
        Assert.Equal(6.92m, result.ExchangeRate);
        Assert.Equal(new DateOnly(2025, 12, 31), result.ExchangeRateDate);
        Assert.Equal("EXTERNAL", result.ExchangeRateSource);
        Assert.False(result.IsContingency);
        await transactionRepository.Received(1).GetIncomeTotalsAsync(
            robertoId,
            startDate,
            endDate,
            Arg.Any<CancellationToken>());
        await exchangeRateProvider.Received(1).GetRateAsync(
            "USD",
            "BOB",
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "UT-CU5-03: Empty period returns zero without provider call")]
    public async Task
        UT_CU5_03_GetBalanceAsync_WithoutIncome_ReturnsZeroWithoutProviderCall()
    {
        // Arrange
        const long personId = 32;
        var startDate = new DateOnly(2025, 12, 1);
        var endDate = new DateOnly(2025, 12, 31);
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var exchangeRateProvider = Substitute.For<IExchangeRateProvider>();
        var exchangeRateRepository = Substitute.For<IExchangeRateRepository>();

        personRepository
            .ExistsAsync(personId, Arg.Any<CancellationToken>())
            .Returns(true);
        conceptRepository
            .ExistsAsync(
                ConceptCodes.Currency.Prefix,
                ConceptCodes.Currency.Bob,
                Arg.Any<CancellationToken>())
            .Returns(true);
        transactionRepository
            .GetIncomeTotalsAsync(
                personId,
                startDate,
                endDate,
                Arg.Any<CancellationToken>())
            .Returns(Array.Empty<CurrencyTotalDto>());

        var exchangeRateService = new ExchangeRateService(
            exchangeRateProvider,
            exchangeRateRepository);
        var service = new BalanceReportService(
            personRepository,
            conceptRepository,
            transactionRepository,
            exchangeRateService);

        // Act
        var result = await service.GetBalanceAsync(
            personId,
            startDate,
            endDate,
            ConceptCodes.Currency.Bob);

        // Assert
        Assert.Equal(0m, result.TotalBob);
        Assert.Equal(0m, result.TotalUsd);
        Assert.Equal(0m, result.ConvertedAmount);
        Assert.Equal(0m, result.TotalBalance);
        Assert.Null(result.ExchangeRate);
        Assert.Null(result.ExchangeRateDate);
        Assert.Null(result.ExchangeRateSource);
        Assert.False(result.IsContingency);
        await exchangeRateProvider.DidNotReceive().GetRateAsync(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
        await exchangeRateRepository.DidNotReceive().GetByDateAsync(
            Arg.Any<short>(),
            Arg.Any<short>(),
            Arg.Any<DateOnly>(),
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "UT-CU5-04: Invalid date range is rejected")]
    public async Task
        UT_CU5_04_GetBalanceAsync_InvalidDateRange_ThrowsInvalidDateRange()
    {
        // Arrange
        const long personId = 33;
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var exchangeRateProvider = Substitute.For<IExchangeRateProvider>();
        var exchangeRateRepository = Substitute.For<IExchangeRateRepository>();
        var exchangeRateService = new ExchangeRateService(
            exchangeRateProvider,
            exchangeRateRepository);
        var service = new BalanceReportService(
            personRepository,
            conceptRepository,
            transactionRepository,
            exchangeRateService);

        // Act
        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.GetBalanceAsync(
                personId,
                new DateOnly(2025, 12, 31),
                new DateOnly(2025, 12, 1),
                ConceptCodes.Currency.Bob));

        // Assert
        Assert.Equal("INVALID_DATE_RANGE", exception.Code);
        Assert.Equal(
            ApplicationExceptionCategory.Validation,
            exception.Category);
        await personRepository.DidNotReceive().ExistsAsync(
            Arg.Any<long>(),
            Arg.Any<CancellationToken>());
        await transactionRepository.DidNotReceive()
            .GetIncomeTotalsAsync(
                Arg.Any<long>(),
                Arg.Any<DateOnly>(),
                Arg.Any<DateOnly>(),
                Arg.Any<CancellationToken>());
        await exchangeRateProvider.DidNotReceive().GetRateAsync(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }
}
