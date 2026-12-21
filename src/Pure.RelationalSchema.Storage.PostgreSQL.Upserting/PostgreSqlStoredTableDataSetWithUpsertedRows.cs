using System.Collections;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Text;
using Pure.Primitives.Abstractions.Bool;
using Pure.Primitives.Abstractions.String;
using Pure.Primitives.Bool;
using Pure.Primitives.String.Operations;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.Storage.Abstractions;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

/// <summary>
/// The stored rows of a table after its upserts. The upserts run as one command the
/// first time any member is read: synchronously through the synchronous members and
/// with <see cref="DbCommand.ExecuteNonQueryAsync(CancellationToken)"/> through
/// <see cref="GetAsyncEnumerator"/> when the connection is a
/// <see cref="DbConnection"/> (synchronously otherwise), on the first
/// <see cref="IAsyncEnumerator{T}.MoveNextAsync"/>. A run that completes is not
/// repeated, whichever path made it; a run that fails or is cancelled is not
/// recorded, so the next read runs the command again.
/// </summary>
[SuppressMessage(
    "Design",
    "CA1001:Types that own disposable fields should be disposable",
    Justification = "The semaphore never creates its wait handle, so it holds nothing "
        + "to dispose."
)]
internal sealed record PostgreSqlStoredTableDataSetWithUpsertedRows : IStoredTableDataSet
{
    private readonly IStoredTableDataSet _dataSet;

    private readonly IDbConnection _connection;

    private readonly IString _schemaName;

    private readonly IEnumerable<IGrouping<IEnumerable<IColumn>, IRow>> _rows;

    private readonly SemaphoreSlim _upserting;

    private bool _upserted;

    public PostgreSqlStoredTableDataSetWithUpsertedRows(
        IStoredTableDataSet dataSet,
        IDbConnection connection,
        IString schemaName,
        IEnumerable<IGrouping<IEnumerable<IColumn>, IRow>> rows
    )
    {
        _dataSet = dataSet;
        _connection = connection;
        _schemaName = schemaName;
        _rows = rows;
        _upserting = new SemaphoreSlim(1, 1);
    }

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public ITable TableSchema =>
        Upserted().BoolValue
            ? _dataSet.TableSchema
            : throw new ArgumentException("Value was not upserted.");

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public Type ElementType =>
        Upserted().BoolValue
            ? _dataSet.ElementType
            : throw new ArgumentException("Value was not upserted.");

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public Expression Expression =>
        Upserted().BoolValue
            ? _dataSet.Expression
            : throw new ArgumentException("Value was not upserted.");

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public IQueryProvider Provider =>
        Upserted().BoolValue
            ? _dataSet.Provider
            : throw new ArgumentException("Value was not upserted.");

    public IEnumerator<IRow> GetEnumerator()
    {
        return Upserted().BoolValue
            ? _dataSet.GetEnumerator()
            : throw new ArgumentException("Value was not upserted.");
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public async IAsyncEnumerator<IRow> GetAsyncEnumerator(
        CancellationToken cancellationToken = default
    )
    {
        await using IAsyncEnumerator<IRow> rows = (
            await UpsertedAsync(cancellationToken)
        ).BoolValue
            ? _dataSet.GetAsyncEnumerator(cancellationToken)
            : throw new ArgumentException("Value was not upserted.");
        while (await rows.MoveNextAsync())
        {
            yield return rows.Current;
        }
    }

    public bool Equals(PostgreSqlStoredTableDataSetWithUpsertedRows? other)
    {
        throw new NotSupportedException();
    }

    public override int GetHashCode()
    {
        throw new NotSupportedException();
    }

    public override string ToString()
    {
        throw new NotSupportedException();
    }

    [SuppressMessage(
        "CodeQuality",
        "IDE0051",
        Justification = "Replaces the generated PrintMembers, which reads the properties"
            + " and so would run the upserts."
    )]
    private bool PrintMembers(StringBuilder builder)
    {
        throw new NotSupportedException();
    }

    private IBool Upserted()
    {
        _upserting.Wait();
        try
        {
            if (!_upserted)
            {
                IString statements = Statements();
                if (statements.TextValue.Length > 0)
                {
                    using IDbCommand command = _connection.CreateCommand();
                    command.CommandText = statements.TextValue;
                    _ = command.ExecuteNonQuery();
                }

                _upserted = true;
            }
        }
        finally
        {
            _ = _upserting.Release();
        }

        return new True();
    }

    private async Task<IBool> UpsertedAsync(CancellationToken cancellationToken)
    {
        if (_connection is not DbConnection connection)
        {
            return Upserted();
        }

        await _upserting.WaitAsync(cancellationToken);
        try
        {
            if (!_upserted)
            {
                IString statements = Statements();
                if (statements.TextValue.Length > 0)
                {
                    await using DbCommand command = connection.CreateCommand();
                    command.CommandText = statements.TextValue;
                    _ = await command.ExecuteNonQueryAsync(cancellationToken);
                }

                _upserted = true;
            }
        }
        finally
        {
            _ = _upserting.Release();
        }

        return new True();
    }

    private IString Statements()
    {
        return new WhitespaceJoinedString(
            _rows
                // The key is checked even when the grouping has no rows.
                .Where(group =>
                    new KeyOfTable(new NonEmptyKey(group.Key), _dataSet.TableSchema).Any()
                )
                .Where(group => group.Any())
                .Select(group => new MergeStatement(
                    _dataSet.TableSchema,
                    _schemaName,
                    group
                ))
        );
    }
}
