using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Pure.Primitives.Abstractions.Bool;
using Pure.Primitives.Abstractions.String;
using Pure.Primitives.Bool;
using Pure.Primitives.String.Operations;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

/// <summary>
/// Statements executed as one command at most once, by whichever of
/// <see cref="Executed"/> and <see cref="ExecutedAsync"/> is called first; nothing
/// is executed when there is no statement. <see cref="ExecutedAsync"/> executes the
/// command with <see cref="DbCommand.ExecuteNonQueryAsync(CancellationToken)"/> when
/// the connection is a <see cref="DbConnection"/>, otherwise as <see cref="Executed"/>
/// does. A run that fails or is cancelled is not recorded, so the next call executes
/// the statements again. Concurrent calls wait for the running one.
/// </summary>
[SuppressMessage(
    "Design",
    "CA1001:Types that own disposable fields should be disposable",
    Justification = "A SemaphoreSlim holds nothing to dispose until its "
        + "AvailableWaitHandle is read, which this type never does."
)]
internal sealed record OnceExecutedStatements
{
    private readonly IDbConnection _connection;

    private readonly IEnumerable<IString> _statements;

    private readonly SemaphoreSlim _gate;

    private bool _executed;

    public OnceExecutedStatements(IDbConnection connection, IEnumerable<IString> statements)
    {
        _connection = connection;
        _statements = statements;
        _gate = new SemaphoreSlim(1, 1);
    }

    public IBool Executed()
    {
        _gate.Wait();
        try
        {
            if (!_executed)
            {
                Execute();
                _executed = true;
            }

            return new True();
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    public async Task<IBool> ExecutedAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!_executed)
            {
                await ExecuteAsync(cancellationToken);
                _executed = true;
            }

            return new True();
        }
        finally
        {
            _ = _gate.Release();
        }
    }

    private void Execute()
    {
        IReadOnlyCollection<IString> statements = [.. _statements];
        if (statements.Count == 0)
        {
            return;
        }

        using IDbCommand command = _connection.CreateCommand();
        command.CommandText = new WhitespaceJoinedString(statements).TextValue;
        _ = command.ExecuteNonQuery();
    }

    private async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        if (_connection is not DbConnection connection)
        {
            Execute();
            return;
        }

        IReadOnlyCollection<IString> statements = [.. _statements];
        if (statements.Count == 0)
        {
            return;
        }

        await using DbCommand command = connection.CreateCommand();
        command.CommandText = new WhitespaceJoinedString(statements).TextValue;
        _ = await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
