using JY_SGFP.Application.DTOs.Incomes;
using JY_SGFP.Application.Exceptions;
using JY_SGFP.Application.Ports;
using JY_SGFP.Application.Services;
using JY_SGFP.Domain.Constants;
using JY_SGFP.Domain.Entities;
using NSubstitute;

using AppException =
    JY_SGFP.Application.Exceptions.ApplicationException;

namespace JY_SGFP.UnitTests.Services;

public sealed class IncomeServiceTests
{
    [Fact(DisplayName = "UT-CU1-01: Valid salary is saved and returned")]
    public async Task
        UT_CU1_01_CreateAsync_ValidSalary_SavesTransactionAndReturnsIncome()
    {
        // Arrange
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var cancellationToken = new CancellationTokenSource().Token;
        var receivedDate = new DateOnly(2025, 12, 1);
        var request = new CreateIncomeRequest
        {
            PersonId = 1,
            Amount = 5000m,
            Description = "Sueldo",
            ReceivedDate = receivedDate,
            Origin = "Empleador",
            Currency = ConceptCodes.Currency.Bob
        };
        Transaction? savedTransaction = null;

        personRepository
            .ExistsAsync(request.PersonId, cancellationToken)
            .Returns(true);
        conceptRepository
            .ExistsAsync(
                ConceptCodes.Currency.Prefix,
                ConceptCodes.Currency.Bob,
                cancellationToken)
            .Returns(true);
        transactionRepository
            .SaveAsync(
                Arg.Do<Transaction>(transaction =>
                    savedTransaction = transaction),
                cancellationToken)
            .Returns(42L);

        var service = new IncomeService(
            personRepository,
            conceptRepository,
            transactionRepository);

        // Act
        var result = await service.CreateAsync(
            request,
            cancellationToken);

        // Assert
        Assert.Equal(42L, result.Id);
        Assert.Equal(1L, result.PersonId);
        Assert.Equal(5000m, result.Amount);
        Assert.Equal("Sueldo", result.Description);
        Assert.Equal(receivedDate, result.ReceivedDate);
        Assert.Equal("Empleador", result.Origin);
        Assert.Equal(ConceptCodes.Currency.Bob, result.Currency);

        Assert.NotNull(savedTransaction);
        Assert.Equal(1L, savedTransaction.PersonId);
        Assert.Equal(5000m, savedTransaction.Amount);
        Assert.Equal(ConceptCodes.Currency.Bob, savedTransaction.Currency);
        Assert.Equal(
            ConceptCodes.TransactionType.Income,
            savedTransaction.TransactionType);
        Assert.Equal("Sueldo", savedTransaction.Description);
        Assert.Equal("Empleador", savedTransaction.Origin);
        Assert.Equal(receivedDate, savedTransaction.ReceivedDate);

        await transactionRepository.Received(1).SaveAsync(
            Arg.Any<Transaction>(),
            cancellationToken);
    }

    [Fact(DisplayName = "UT-CU1-02: Euro currency is rejected")]
    public async Task
        UT_CU1_02_CreateAsync_EuroCurrency_ThrowsCurrencyNotSupported()
    {
        // Arrange
        const short euro = 3;
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var request = new CreateIncomeRequest
        {
            PersonId = 2,
            Amount = 1000m,
            Description = "Consultoría",
            ReceivedDate = new DateOnly(2025, 12, 1),
            Origin = "Cliente",
            Currency = euro
        };

        personRepository
            .ExistsAsync(request.PersonId, Arg.Any<CancellationToken>())
            .Returns(true);

        var service = new IncomeService(
            personRepository,
            conceptRepository,
            transactionRepository);

        // Act
        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.CreateAsync(request));

        // Assert
        Assert.Equal("CURRENCY_NOT_SUPPORTED", exception.Code);
        Assert.Equal(
            ApplicationExceptionCategory.BusinessRule,
            exception.Category);
        await transactionRepository.DidNotReceive().SaveAsync(
            Arg.Any<Transaction>(),
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "UT-CU1-03: Negative amount is rejected")]
    public async Task
        UT_CU1_03_CreateAsync_NegativeAmount_ThrowsInvalidAmount()
    {
        // Arrange
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var request = new CreateIncomeRequest
        {
            PersonId = 1,
            Amount = -500m,
            Description = "Ajuste",
            ReceivedDate = new DateOnly(2025, 12, 1),
            Origin = "Otro",
            Currency = ConceptCodes.Currency.Bob
        };

        personRepository
            .ExistsAsync(request.PersonId, Arg.Any<CancellationToken>())
            .Returns(true);
        conceptRepository
            .ExistsAsync(
                ConceptCodes.Currency.Prefix,
                ConceptCodes.Currency.Bob,
                Arg.Any<CancellationToken>())
            .Returns(true);

        var service = new IncomeService(
            personRepository,
            conceptRepository,
            transactionRepository);

        // Act
        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.CreateAsync(request));

        // Assert
        Assert.Equal("INVALID_AMOUNT", exception.Code);
        Assert.Equal(
            ApplicationExceptionCategory.Validation,
            exception.Category);
        await transactionRepository.DidNotReceive().SaveAsync(
            Arg.Any<Transaction>(),
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "UT-CU1-04: Missing person is rejected")]
    public async Task
        UT_CU1_04_CreateAsync_MissingPerson_ThrowsPersonNotFound()
    {
        // Arrange
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var request = new CreateIncomeRequest
        {
            PersonId = 999,
            Amount = 5000m,
            Description = "Sueldo",
            ReceivedDate = new DateOnly(2025, 12, 1),
            Origin = "Empleador",
            Currency = ConceptCodes.Currency.Bob
        };

        personRepository
            .ExistsAsync(request.PersonId, Arg.Any<CancellationToken>())
            .Returns(false);

        var service = new IncomeService(
            personRepository,
            conceptRepository,
            transactionRepository);

        // Act
        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.CreateAsync(request));

        // Assert
        Assert.Equal("PERSON_NOT_FOUND", exception.Code);
        Assert.Equal(
            ApplicationExceptionCategory.NotFound,
            exception.Category);
        await transactionRepository.DidNotReceive().SaveAsync(
            Arg.Any<Transaction>(),
            Arg.Any<CancellationToken>());
    }
}
