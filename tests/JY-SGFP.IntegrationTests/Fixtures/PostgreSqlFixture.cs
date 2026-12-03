using System.Globalization;
using System.Text;
using Npgsql;
using Testcontainers.PostgreSql;

namespace JY_SGFP.IntegrationTests.Fixtures;

public sealed class PostgreSqlFixture : IAsyncLifetime
{
    private static readonly string[] BootstrapScripts =
    [
        "01_create_tables.sql",
        "02_create_indexes.sql",
        "03_seed_concepts.sql"
    ];

    private const string CreateConceptSnapshotSql =
        """
        CREATE SCHEMA test_fixture;

        CREATE TABLE test_fixture.sgcon_seed AS
        SELECT
            conprefij,
            concorrel,
            convalnum,
            condescri,
            conmarbaj,
            confecreg,
            confecact
        FROM public.sgcon;
        """;

    private const string ResetSql =
        """
        TRUNCATE TABLE
            public.sgtrn,
            public.sgtca,
            public.sgper,
            public.sgcon
        RESTART IDENTITY;

        INSERT INTO public.sgcon (
            conprefij,
            concorrel,
            convalnum,
            condescri,
            conmarbaj,
            confecreg,
            confecact
        )
        SELECT
            conprefij,
            concorrel,
            convalnum,
            condescri,
            conmarbaj,
            confecreg,
            confecact
        FROM test_fixture.sgcon_seed
        ORDER BY conprefij, concorrel;
        """;

    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:18-alpine")
            .WithDatabase("jy_sgfp_test")
            .WithUsername("test_user")
            .WithPassword("test_password")
            .Build();

    private readonly SemaphoreSlim _resetLock = new(1, 1);
    private NpgsqlDataSource? _dataSource;

    public string ConnectionString =>
        _container.GetConnectionString();

    public CustomWebApplicationFactory Factory { get; private set; } = null!;

    private NpgsqlDataSource DataSource =>
        _dataSource ?? throw new InvalidOperationException(
            "El fixture PostgreSQL no fue inicializado.");

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        _dataSource = NpgsqlDataSource.Create(ConnectionString);

        foreach (var script in BootstrapScripts)
        {
            await ExecuteScriptAsync(script);
        }

        await ExecuteAsync(CreateConceptSnapshotSql);

        Factory = new CustomWebApplicationFactory(
            ConnectionString);
    }

    public async Task ResetDatabaseAsync(
        CancellationToken cancellationToken = default)
    {
        await _resetLock.WaitAsync(cancellationToken);

        try
        {
            await using var connection =
                await DataSource.OpenConnectionAsync(
                    cancellationToken);
            await using var transaction =
                await connection.BeginTransactionAsync(
                    cancellationToken);
            await using var command = new NpgsqlCommand(
                ResetSql,
                connection,
                transaction);

            await command.ExecuteNonQueryAsync(
                cancellationToken);
            await transaction.CommitAsync(
                cancellationToken);

            Factory.ResetExchangeRateHandler();
        }
        finally
        {
            _resetLock.Release();
        }
    }

    public ValueTask<NpgsqlConnection> OpenConnectionAsync(
        CancellationToken cancellationToken = default)
    {
        return DataSource.OpenConnectionAsync(
            cancellationToken);
    }

    public async Task<int> ExecuteAsync(
        string sql,
        Action<NpgsqlParameterCollection>? bind = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection =
            await DataSource.OpenConnectionAsync(
                cancellationToken);
        await using var command = new NpgsqlCommand(
            sql,
            connection);

        bind?.Invoke(command.Parameters);

        return await command.ExecuteNonQueryAsync(
            cancellationToken);
    }

    public async Task<T> ScalarAsync<T>(
        string sql,
        Action<NpgsqlParameterCollection>? bind = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection =
            await DataSource.OpenConnectionAsync(
                cancellationToken);
        await using var command = new NpgsqlCommand(
            sql,
            connection);

        bind?.Invoke(command.Parameters);

        var value = await command.ExecuteScalarAsync(
            cancellationToken);

        if (value is T typedValue)
        {
            return typedValue;
        }

        return (T)Convert.ChangeType(
            value!,
            typeof(T),
            CultureInfo.InvariantCulture);
    }

    public Task<long> InsertPersonAsync(
        string firstName,
        string lastName,
        CancellationToken cancellationToken = default)
    {
        const string sql =
            """
            INSERT INTO public.sgper (
                pernombre,
                perapeuno,
                perfecnac,
                pergenero
            )
            VALUES (
                @firstName,
                @lastName,
                @birthDate,
                @gender
            )
            RETURNING percodcli;
            """;

        return ScalarAsync<long>(
            sql,
            parameters =>
            {
                parameters.AddWithValue("firstName", firstName);
                parameters.AddWithValue("lastName", lastName);
                parameters.AddWithValue(
                    "birthDate",
                    new DateOnly(1990, 1, 1));
                parameters.AddWithValue("gender", (short)1);
            },
            cancellationToken);
    }

    public async Task<long> InsertTransactionAsync(
        long personId,
        decimal amount,
        short currency,
        short transactionType,
        string description,
        string origin,
        DateOnly receivedDate,
        short deletionMark = 0,
        long? forcedId = null,
        DateTimeOffset? createdAt = null,
        CancellationToken cancellationToken = default)
    {
        var sql = forcedId.HasValue
            ?
            """
            INSERT INTO public.sgtrn (
                trnidtran,
                trncodcli,
                trnmonval,
                trnmoneda,
                trntiptra,
                trndescri,
                trnorigen,
                trnmarbaj,
                trnfecing,
                trnfecreg
            )
            OVERRIDING SYSTEM VALUE
            VALUES (
                @id,
                @personId,
                @amount,
                @currency,
                @transactionType,
                @description,
                @origin,
                @deletionMark,
                @receivedDate,
                @createdAt
            )
            RETURNING trnidtran;
            """
            :
            """
            INSERT INTO public.sgtrn (
                trncodcli,
                trnmonval,
                trnmoneda,
                trntiptra,
                trndescri,
                trnorigen,
                trnmarbaj,
                trnfecing,
                trnfecreg
            )
            VALUES (
                @personId,
                @amount,
                @currency,
                @transactionType,
                @description,
                @origin,
                @deletionMark,
                @receivedDate,
                @createdAt
            )
            RETURNING trnidtran;
            """;

        await using var connection =
            await DataSource.OpenConnectionAsync(
                cancellationToken);
        await using var transaction =
            await connection.BeginTransactionAsync(
                cancellationToken);
        await using var command = new NpgsqlCommand(
            sql,
            connection,
            transaction);

        if (forcedId.HasValue)
        {
            command.Parameters.AddWithValue(
                "id",
                forcedId.Value);
        }

        command.Parameters.AddWithValue("personId", personId);
        command.Parameters.AddWithValue("amount", amount);
        command.Parameters.AddWithValue("currency", currency);
        command.Parameters.AddWithValue(
            "transactionType",
            transactionType);
        command.Parameters.AddWithValue(
            "description",
            description);
        command.Parameters.AddWithValue("origin", origin);
        command.Parameters.AddWithValue(
            "deletionMark",
            deletionMark);
        command.Parameters.AddWithValue(
            "receivedDate",
            receivedDate);
        command.Parameters.AddWithValue(
            "createdAt",
            createdAt ?? DateTimeOffset.UtcNow);

        var result = await command.ExecuteScalarAsync(
            cancellationToken);

        if (forcedId.HasValue)
        {
            await using var sequenceCommand = new NpgsqlCommand(
                """
                SELECT setval(
                    pg_get_serial_sequence(
                        'public.sgtrn',
                        'trnidtran'),
                    (SELECT MAX(trnidtran) FROM public.sgtrn),
                    true);
                """,
                connection,
                transaction);

            await sequenceCommand.ExecuteScalarAsync(
                cancellationToken);
        }

        await transaction.CommitAsync(
            cancellationToken);

        return (long)result!;
    }

    public Task InsertExchangeRateAsync(
        decimal rate,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        const string sql =
            """
            INSERT INTO public.sgtca (
                tcamonori,
                tcamondes,
                tcavalcam,
                tcafeccam
            )
            VALUES (2, 1, @rate, @date);
            """;

        return ExecuteAsync(
            sql,
            parameters =>
            {
                parameters.AddWithValue("rate", rate);
                parameters.AddWithValue("date", date);
            },
            cancellationToken);
    }

    private async Task ExecuteScriptAsync(
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(
            AppContext.BaseDirectory,
            "database",
            fileName);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"No se encontró el script SQL '{fileName}'.",
                path);
        }

        var sql = await File.ReadAllTextAsync(
            path,
            Encoding.UTF8,
            cancellationToken);

        await ExecuteAsync(
            sql,
            cancellationToken: cancellationToken);
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        if (_dataSource is not null)
        {
            await _dataSource.DisposeAsync();
        }

        await _container.DisposeAsync();
        _resetLock.Dispose();
    }
}
