using JY_SGFP.Application.DTOs.Transactions;
using JY_SGFP.Application.Exceptions;
using JY_SGFP.Application.Ports;
using JY_SGFP.Application.Services;
using JY_SGFP.Domain.Constants;
using NSubstitute;

using AppException =
    JY_SGFP.Application.Exceptions.ApplicationException;

namespace JY_SGFP.UnitTests.Services;

public sealed class TransactionServiceTests
{
    [Fact(DisplayName = "UT-CU2-01: Fifteen incomes are returned")]
    public async Task
        UT_CU2_01_GetHistoryAsync_FifteenIncomes_ReturnsCompleteHistory()
    {
        // Arrange
        const long anaId = 10;
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var cancellationToken = new CancellationTokenSource().Token;
        IReadOnlyList<TransactionHistoryDto> incomes = Enumerable
            .Range(1, 15)
            .Select(day => new TransactionHistoryDto(
                Id: day,
                PersonId: anaId,
                Amount: 100m * day,
                Description: $"Ingreso {day}",
                ReceivedDate: new DateOnly(2025, 11, day),
                Origin: "Actividad independiente",
                Currency: ConceptCodes.Currency.Bob,
                CurrencyDescription: "BOB",
                TransactionType: ConceptCodes.TransactionType.Income,
                TransactionTypeDescription: "Ingreso",
                CreatedAt: new DateTimeOffset(
                    2025,
                    11,
                    day,
                    12,
                    0,
                    0,
                    TimeSpan.Zero)))
            .ToArray();

        personRepository
            .ExistsAsync(anaId, cancellationToken)
            .Returns(true);
        conceptRepository
            .ExistsAsync(
                ConceptCodes.TransactionType.Prefix,
                ConceptCodes.TransactionType.Income,
                cancellationToken)
            .Returns(true);
        transactionRepository
            .GetTransactionsAsync(
                anaId,
                ConceptCodes.TransactionType.Income,
                cancellationToken)
            .Returns(incomes);

        var service = new TransactionService(
            personRepository,
            conceptRepository,
            transactionRepository);

        // Act
        var result = await service.GetHistoryAsync(
            anaId,
            ConceptCodes.TransactionType.Income,
            cancellationToken);

        // Assert
        Assert.Equal(15, result.Count);
        Assert.Equal(incomes, result);
        Assert.Equal(new DateOnly(2025, 11, 1), result[0].ReceivedDate);
        Assert.Equal(new DateOnly(2025, 11, 15), result[14].ReceivedDate);
        await transactionRepository.Received(1).GetTransactionsAsync(
            anaId,
            ConceptCodes.TransactionType.Income,
            cancellationToken);
    }

    [Fact(DisplayName = "UT-CU2-02: Person without incomes returns empty history")]
    public async Task
        UT_CU2_02_GetHistoryAsync_PersonWithoutIncomes_ReturnsEmptyList()
    {
        // Arrange
        const long personId = 11;
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();

        personRepository
            .ExistsAsync(personId, Arg.Any<CancellationToken>())
            .Returns(true);
        conceptRepository
            .ExistsAsync(
                ConceptCodes.TransactionType.Prefix,
                ConceptCodes.TransactionType.Income,
                Arg.Any<CancellationToken>())
            .Returns(true);
        transactionRepository
            .GetTransactionsAsync(
                personId,
                ConceptCodes.TransactionType.Income,
                Arg.Any<CancellationToken>())
            .Returns(Array.Empty<TransactionHistoryDto>());

        var service = new TransactionService(
            personRepository,
            conceptRepository,
            transactionRepository);

        // Act
        var result = await service.GetHistoryAsync(
            personId,
            ConceptCodes.TransactionType.Income);

        // Assert
        Assert.Empty(result);
        await transactionRepository.Received(1).GetTransactionsAsync(
            personId,
            ConceptCodes.TransactionType.Income,
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "UT-CU2-03: Missing person cannot query history")]
    public async Task
        UT_CU2_03_GetHistoryAsync_MissingPerson_ThrowsPersonNotFound()
    {
        // Arrange
        const long personId = 999;
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();

        personRepository
            .ExistsAsync(personId, Arg.Any<CancellationToken>())
            .Returns(false);

        var service = new TransactionService(
            personRepository,
            conceptRepository,
            transactionRepository);

        // Act
        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.GetHistoryAsync(
                personId,
                ConceptCodes.TransactionType.Income));

        // Assert
        Assert.Equal("PERSON_NOT_FOUND", exception.Code);
        Assert.Equal(
            ApplicationExceptionCategory.NotFound,
            exception.Category);
        await transactionRepository.DidNotReceive()
            .GetTransactionsAsync(
                Arg.Any<long>(),
                Arg.Any<short>(),
                Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "UT-CU2-04: Zero person identifier is rejected")]
    public async Task
        UT_CU2_04_GetHistoryAsync_ZeroPersonId_ThrowsInvalidPersonId()
    {
        // Arrange
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var service = new TransactionService(
            personRepository,
            conceptRepository,
            transactionRepository);

        // Act
        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.GetHistoryAsync(
                0,
                ConceptCodes.TransactionType.Income));

        // Assert
        Assert.Equal("INVALID_PERSON_ID", exception.Code);
        Assert.Equal(
            ApplicationExceptionCategory.Validation,
            exception.Category);
        await personRepository.DidNotReceive().ExistsAsync(
            Arg.Any<long>(),
            Arg.Any<CancellationToken>());
        await transactionRepository.DidNotReceive()
            .GetTransactionsAsync(
                Arg.Any<long>(),
                Arg.Any<short>(),
                Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "UT-CU3-01: Existing income returns complete details")]
    public async Task
        UT_CU3_01_GetByIdAsync_ExistingIncome_ReturnsCompleteDetails()
    {
        // Arrange
        const long transactionId = 42;
        const long pedroId = 20;
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var cancellationToken = new CancellationTokenSource().Token;
        var createdAt = new DateTimeOffset(
            2025,
            12,
            1,
            14,
            30,
            0,
            TimeSpan.Zero);
        var expected = new TransactionHistoryDto(
            Id: transactionId,
            PersonId: pedroId,
            Amount: 5000m,
            Description: "Sueldo",
            ReceivedDate: new DateOnly(2025, 12, 1),
            Origin: "Empleador",
            Currency: ConceptCodes.Currency.Bob,
            CurrencyDescription: "BOB",
            TransactionType: ConceptCodes.TransactionType.Income,
            TransactionTypeDescription: "Ingreso",
            CreatedAt: createdAt);

        transactionRepository
            .GetByIdAsync(transactionId, cancellationToken)
            .Returns(expected);

        var service = new TransactionService(
            personRepository,
            conceptRepository,
            transactionRepository);

        // Act
        var result = await service.GetByIdAsync(
            transactionId,
            cancellationToken);

        // Assert
        Assert.Equal(transactionId, result.Id);
        Assert.Equal(pedroId, result.PersonId);
        Assert.Equal(5000m, result.Amount);
        Assert.Equal("Sueldo", result.Description);
        Assert.Equal(new DateOnly(2025, 12, 1), result.ReceivedDate);
        Assert.Equal("Empleador", result.Origin);
        Assert.Equal(ConceptCodes.Currency.Bob, result.Currency);
        Assert.Equal("BOB", result.CurrencyDescription);
        Assert.Equal(
            ConceptCodes.TransactionType.Income,
            result.TransactionType);
        Assert.Equal("Ingreso", result.TransactionTypeDescription);
        Assert.Equal(createdAt, result.CreatedAt);
        await transactionRepository.Received(1).GetByIdAsync(
            transactionId,
            cancellationToken);
    }

    [Fact(DisplayName = "UT-CU3-02: Missing income is rejected")]
    public async Task
        UT_CU3_02_GetByIdAsync_MissingIncome_ThrowsTransactionNotFound()
    {
        // Arrange
        const long transactionId = 999;
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();

        transactionRepository
            .GetByIdAsync(transactionId, Arg.Any<CancellationToken>())
            .Returns((TransactionHistoryDto?)null);

        var service = new TransactionService(
            personRepository,
            conceptRepository,
            transactionRepository);

        // Act
        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.GetByIdAsync(transactionId));

        // Assert
        Assert.Equal("TRANSACTION_NOT_FOUND", exception.Code);
        Assert.Equal(
            ApplicationExceptionCategory.NotFound,
            exception.Category);
        await transactionRepository.Received(1).GetByIdAsync(
            transactionId,
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "UT-CU3-03: Zero transaction identifier is rejected")]
    public async Task
        UT_CU3_03_GetByIdAsync_ZeroId_ThrowsInvalidTransactionId()
    {
        // Arrange
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var service = new TransactionService(
            personRepository,
            conceptRepository,
            transactionRepository);

        // Act
        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.GetByIdAsync(0));

        // Assert
        Assert.Equal("INVALID_TRANSACTION_ID", exception.Code);
        Assert.Equal(
            ApplicationExceptionCategory.Validation,
            exception.Category);
        await transactionRepository.DidNotReceive().GetByIdAsync(
            Arg.Any<long>(),
            Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "UT-CU3-04: Negative transaction identifier is rejected")]
    public async Task
        UT_CU3_04_GetByIdAsync_NegativeId_ThrowsInvalidTransactionId()
    {
        // Arrange
        var personRepository = Substitute.For<IPersonRepository>();
        var conceptRepository = Substitute.For<IConceptRepository>();
        var transactionRepository = Substitute.For<ITransactionRepository>();
        var service = new TransactionService(
            personRepository,
            conceptRepository,
            transactionRepository);

        // Act
        var exception = await Assert.ThrowsAsync<AppException>(
            () => service.GetByIdAsync(-1));

        // Assert
        Assert.Equal("INVALID_TRANSACTION_ID", exception.Code);
        Assert.Equal(
            ApplicationExceptionCategory.Validation,
            exception.Category);
        await transactionRepository.DidNotReceive().GetByIdAsync(
            Arg.Any<long>(),
            Arg.Any<CancellationToken>());
    }
}
