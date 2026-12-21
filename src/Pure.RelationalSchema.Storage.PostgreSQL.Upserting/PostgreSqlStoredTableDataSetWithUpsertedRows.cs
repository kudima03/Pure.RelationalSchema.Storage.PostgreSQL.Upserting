using System.Collections;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Text;
using Pure.Primitives.Abstractions.Bool;
using Pure.Primitives.Bool;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.Storage.Abstractions;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

/// <summary>
/// The stored rows of a table after its upserts. The first time any member is read,
/// every run of upserts that has not run yet runs as one command, in the supplied
/// order: synchronously through the synchronous members and with
/// <see cref="DbCommand.ExecuteNonQueryAsync(CancellationToken)"/> through
/// <see cref="GetAsyncEnumerator"/> when the connection is a
/// <see cref="DbConnection"/> (synchronously otherwise), on the first
/// <see cref="IAsyncEnumerator{T}.MoveNextAsync"/>. A run that completes is not
/// repeated, whichever dataset or path made it; a run that fails or is cancelled is
/// not recorded, so the next read runs the command again.
/// </summary>
internal sealed record PostgreSqlStoredTableDataSetWithUpsertedRows : IStoredTableDataSet
{
    private readonly IStoredTableDataSet _dataSet;

    private readonly IEnumerable<OnceExecutedStatements> _runs;

    public PostgreSqlStoredTableDataSetWithUpsertedRows(
        IStoredTableDataSet dataSet,
        IEnumerable<OnceExecutedStatements> runs
    )
    {
        _dataSet = dataSet;
        _runs = runs;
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
        foreach (OnceExecutedStatements run in _runs)
        {
            _ = run.Executed();
        }

        return new True();
    }

    private async Task<IBool> UpsertedAsync(CancellationToken cancellationToken)
    {
        foreach (OnceExecutedStatements run in _runs)
        {
            _ = await run.ExecutedAsync(cancellationToken);
        }

        return new True();
    }
}
