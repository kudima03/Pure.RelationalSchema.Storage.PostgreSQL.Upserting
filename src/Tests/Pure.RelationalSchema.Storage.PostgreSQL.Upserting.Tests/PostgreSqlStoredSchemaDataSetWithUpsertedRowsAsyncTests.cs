using System.Data;
using Npgsql;
using Pure.Collections.Generic;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.HashCodes;
using Pure.RelationalSchema.Storage.Abstractions;
using Pure.RelationalSchema.Storage.PostgreSQL.Upserting.Tests.Fakes;
using String = Pure.Primitives.String.String;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting.Tests;

public sealed record PostgreSqlStoredSchemaDataSetWithUpsertedRowsAsyncTests
    : IAsyncLifetime,
        IDisposable
{
    private DatabaseFixture? _fixture;

    [Fact]
    public async Task AsynchronousEnumerationUpsertsOnlyOnce()
    {
        IStoredTableDataSet dataSet = UpsertingOrder();

        _ = await dataSet.ToArrayAsync();
        _fixture!.Seed(_fixture.Orders, ["1", "seeded"]);
        _ = await dataSet.ToArrayAsync();

        Assert.Equal(["1|seeded", "1|upserted"], _fixture.Stored(_fixture.Orders));
    }

    [Fact]
    public async Task SynchronousMembersDoNotUpsertAfterAsynchronousEnumeration()
    {
        IStoredTableDataSet dataSet = UpsertingOrder();

        _ = await dataSet.ToArrayAsync();
        _fixture!.Seed(_fixture.Orders, ["1", "seeded"]);
        _ = dataSet.TableSchema;
        _ = dataSet.ElementType;
        _ = dataSet.Expression;
        _ = dataSet.Provider;
        _ = dataSet.AsEnumerable().Count();

        Assert.Equal(["1|seeded", "1|upserted"], _fixture.Stored(_fixture.Orders));
    }

    [Fact]
    public async Task AsynchronousEnumerationDoesNotUpsertAfterSynchronousMember()
    {
        IStoredTableDataSet dataSet = UpsertingOrder();

        _ = dataSet.Expression;
        _fixture!.Seed(_fixture.Orders, ["1", "seeded"]);
        _ = await dataSet.ToArrayAsync();

        Assert.Equal(["1|seeded", "1|upserted"], _fixture.Stored(_fixture.Orders));
    }

    [Fact]
    public async Task UpsertsOnFirstMoveOfAsynchronousEnumerator()
    {
        IStoredTableDataSet dataSet = UpsertingOrder();

        await using IAsyncEnumerator<IRow> rows = dataSet.GetAsyncEnumerator();
        Assert.Empty(_fixture!.Stored(_fixture.Orders));
        Assert.False(await rows.MoveNextAsync());

        Assert.Equal(["1|upserted"], _fixture.Stored(_fixture.Orders));
    }

    [Fact]
    public async Task CancellationReachesCommand()
    {
        IStoredTableDataSet dataSet = UpsertingOrder();
        // Fails the statement instead of hanging the test if the token never
        // reaches the command.
        Execute("SET lock_timeout = '10s';");
        using (IDbConnection locking = _fixture!.Locking(_fixture.Orders))
        {
            using CancellationTokenSource cancellation = new CancellationTokenSource(
                TimeSpan.FromMilliseconds(500)
            );

            _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
                await dataSet.ToArrayAsync(cancellation.Token)
            );
        }

        Assert.Empty(_fixture.Stored(_fixture.Orders));
    }

    [Fact]
    public async Task CancelledUpsertRunsAgainOnNextEnumeration()
    {
        IStoredTableDataSet dataSet = UpsertingOrder();
        Execute("SET lock_timeout = '10s';");
        using (IDbConnection locking = _fixture!.Locking(_fixture.Orders))
        {
            using CancellationTokenSource cancellation = new CancellationTokenSource(
                TimeSpan.FromMilliseconds(500)
            );
            _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
                await dataSet.ToArrayAsync(cancellation.Token)
            );
        }

        _ = await dataSet.ToArrayAsync();

        Assert.Equal(["1|upserted"], _fixture.Stored(_fixture.Orders));
    }

    [Fact]
    public async Task CancelledTokenUpsertsNothing()
    {
        IStoredTableDataSet dataSet = UpsertingOrder();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await dataSet.ToArrayAsync(cancellation.Token)
        );

        Assert.Empty(_fixture!.Stored(_fixture.Orders));
    }

    [Fact]
    public async Task FailedAsynchronousUpsertRunsAgainOnNextEnumeration()
    {
        IStoredTableDataSet dataSet = RenamingAlice();

        PostgresException exception = await Assert.ThrowsAsync<PostgresException>(
            async () => await dataSet.ToArrayAsync()
        );
        Assert.Equal(PostgresErrorCodes.NotNullViolation, exception.SqlState);
        _fixture!.Seed(_fixture.Users, ["1", "Alice", "30", "true"]);
        _ = await dataSet.ToArrayAsync();

        Assert.Equal(["1|Alicia|30|true"], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public void FailedSynchronousUpsertRunsAgainOnNextAccess()
    {
        IStoredTableDataSet dataSet = RenamingAlice();

        PostgresException exception = Assert.Throws<PostgresException>(() =>
            dataSet.TableSchema
        );
        Assert.Equal(PostgresErrorCodes.NotNullViolation, exception.SqlState);
        _fixture!.Seed(_fixture.Users, ["1", "Alice", "30", "true"]);
        _ = dataSet.TableSchema;

        Assert.Equal(["1|Alicia|30|true"], _fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task PassesCancellationTokenToWrappedEnumerator()
    {
        IStoredTableDataSet dataSet = new PostgreSqlStoredSchemaDataSetWithUpsertedRows(
            new FakeStoredSchemaDataSet(
                _fixture!.Schema,
                _fixture.Connection,
                _ => [Order("1", "first"), Order("2", "second")]
            ),
            [
                new TableUpserts(
                    _fixture.Orders,
                    new Upsert([_fixture.OrderId], Order("1", "upserted"))
                ),
            ]
        )[_fixture.Orders];
        using CancellationTokenSource cancellation = new CancellationTokenSource();

        await using IAsyncEnumerator<IRow> rows = dataSet.GetAsyncEnumerator(
            cancellation.Token
        );
        Assert.True(await rows.MoveNextAsync());
        await cancellation.CancelAsync();

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await rows.MoveNextAsync()
        );
    }

    [Fact]
    public async Task AsynchronousEnumerationOverNonDbConnectionUpsertsOnlyOnce()
    {
        IStoredTableDataSet dataSet = new PostgreSqlStoredSchemaDataSetWithUpsertedRows(
            new FakeStoredSchemaDataSet(
                _fixture!.Schema,
                new NonDbConnection(_fixture.Connection),
                _ => []
            ),
            [
                new TableUpserts(
                    _fixture.Orders,
                    new Upsert([_fixture.OrderId], Order("1", "upserted"))
                ),
            ]
        )[_fixture.Orders];

        _ = await dataSet.ToArrayAsync();
        Assert.Equal(["1|upserted"], _fixture.Stored(_fixture.Orders));
        _fixture.Seed(_fixture.Orders, ["1", "seeded"]);
        _ = await dataSet.ToArrayAsync();
        _ = dataSet.TableSchema;

        Assert.Equal(["1|seeded", "1|upserted"], _fixture.Stored(_fixture.Orders));
    }

    [Fact]
    public async Task AsynchronousEnumerationWithoutRowsExecutesNothing()
    {
        _fixture!.Seed(_fixture.Orders, ["1", "seeded"]);
        IStoredTableDataSet dataSet = Upserting(new Upsert([_fixture.OrderId]));

        _ = await dataSet.ToArrayAsync();

        Assert.Equal(["1|seeded"], _fixture.Stored(_fixture.Orders));
    }

    [Fact]
    public async Task AsynchronousEnumerationChecksKey()
    {
        IStoredTableDataSet dataSet = Upserting(new Upsert([], Order("1", "upserted")));

        _ = await Assert.ThrowsAsync<ArgumentException>(async () =>
            await dataSet.ToArrayAsync()
        );

        Assert.Empty(_fixture!.Stored(_fixture.Orders));
    }

    [Fact]
    public async Task AsynchronousEnumerationRunsSeparatedRunsOfTableInOrder()
    {
        IStoredTableDataSet orders = RenamingOrderAroundUsers(_fixture!.Connection);

        _ = await orders.ToArrayAsync();
        _ = await orders.ToArrayAsync();

        Assert.Equal(["2|First"], _fixture.Stored(_fixture.Orders));
        Assert.Empty(_fixture.Stored(_fixture.Users));
    }

    [Fact]
    public async Task AsynchronousEnumerationOverNonDbConnectionRunsSeparatedRunsInOrder()
    {
        IStoredTableDataSet orders = RenamingOrderAroundUsers(
            new NonDbConnection(_fixture!.Connection)
        );

        _ = await orders.ToArrayAsync();
        _ = await orders.ToArrayAsync();

        Assert.Equal(["2|First"], _fixture.Stored(_fixture.Orders));
        Assert.Empty(_fixture.Stored(_fixture.Users));
    }

    public void Dispose()
    {
        _fixture?.Dispose();
    }

    public Task DisposeAsync()
    {
        Dispose();
        return Task.CompletedTask;
    }

    public Task InitializeAsync()
    {
        _fixture = new DatabaseFixture();
        return Task.CompletedTask;
    }

    private static KeyValuePair<IColumn, ICell> Cell(IColumn column, string value)
    {
        return new KeyValuePair<IColumn, ICell>(column, new Cell(new String(value)));
    }

    private static IRow Row(params IEnumerable<KeyValuePair<IColumn, ICell>> cells)
    {
        return new Row(
            new Dictionary<KeyValuePair<IColumn, ICell>, IColumn, ICell>(
                cells,
                x => x.Key,
                x => x.Value,
                x => new ColumnHash(x)
            )
        );
    }

    private IRow Order(string id, string note)
    {
        return Row(Cell(_fixture!.OrderId, id), Cell(_fixture.Note, note));
    }

    private IStoredTableDataSet UpsertingOrder()
    {
        return Upserting(new Upsert([_fixture!.OrderId], Order("1", "upserted")));
    }

    private IStoredTableDataSet Upserting(IGrouping<IEnumerable<IColumn>, IRow> upsert)
    {
        return new PostgreSqlStoredSchemaDataSetWithUpsertedRows(
            new FakeStoredSchemaDataSet(_fixture!.Schema, _fixture.Connection, _ => []),
            [new TableUpserts(_fixture.Orders, upsert)]
        )[_fixture.Orders];
    }

    /// <summary>
    /// Renames the user 1 with only the key and the name: the update succeeds once
    /// the user is stored, the insert fails on the missing columns.
    /// </summary>
    private IStoredTableDataSet RenamingAlice()
    {
        return new PostgreSqlStoredSchemaDataSetWithUpsertedRows(
            new FakeStoredSchemaDataSet(_fixture!.Schema, _fixture.Connection, _ => []),
            [
                new TableUpserts(
                    _fixture.Users,
                    new Upsert(
                        [_fixture.Id],
                        Row(Cell(_fixture.Id, "1"), Cell(_fixture.Name, "Alicia"))
                    )
                ),
            ]
        )[_fixture.Users];
    }

    /// <summary>
    /// Inserts the order 1, then (after an upsert of another table) changes its id by
    /// its note: the second run matches the order only after the first has run.
    /// </summary>
    private IStoredTableDataSet RenamingOrderAroundUsers(IDbConnection connection)
    {
        return new PostgreSqlStoredSchemaDataSetWithUpsertedRows(
            new FakeStoredSchemaDataSet(_fixture!.Schema, connection, _ => []),
            [
                new TableUpserts(
                    _fixture.Orders,
                    new Upsert([_fixture.OrderId], Order("1", "First"))
                ),
                new TableUpserts(
                    _fixture.Users,
                    new Upsert(
                        [_fixture.Id],
                        Row(
                            Cell(_fixture.Id, "1"),
                            Cell(_fixture.Name, "Alice"),
                            Cell(_fixture.Age, "30"),
                            Cell(_fixture.Active, "true")
                        )
                    )
                ),
                new TableUpserts(
                    _fixture.Orders,
                    new Upsert([_fixture.Note], Order("2", "First"))
                ),
            ]
        )[_fixture.Orders];
    }

    private void Execute(string sql)
    {
        using IDbCommand command = _fixture!.Connection.CreateCommand();
        command.CommandText = sql;
        _ = command.ExecuteNonQuery();
    }
}
