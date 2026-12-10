using System.Data;
using System.Diagnostics.CodeAnalysis;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting.Tests.Fakes;

/// <summary>
/// An <see cref="IDbConnection"/> that is not a
/// <see cref="System.Data.Common.DbConnection"/>, over a connection it does not own.
/// </summary>
internal sealed record NonDbConnection : IDbConnection
{
    private readonly IDbConnection _connection;

    public NonDbConnection(IDbConnection connection)
    {
        _connection = connection;
    }

    [AllowNull]
    public string ConnectionString
    {
        get => _connection.ConnectionString;
        set => _connection.ConnectionString = value;
    }

    public int ConnectionTimeout => _connection.ConnectionTimeout;

    public string Database => _connection.Database;

    public ConnectionState State => _connection.State;

    public IDbTransaction BeginTransaction()
    {
        return _connection.BeginTransaction();
    }

    public IDbTransaction BeginTransaction(IsolationLevel il)
    {
        return _connection.BeginTransaction(il);
    }

    public void ChangeDatabase(string databaseName)
    {
        _connection.ChangeDatabase(databaseName);
    }

    public void Close()
    {
        _connection.Close();
    }

    public IDbCommand CreateCommand()
    {
        return _connection.CreateCommand();
    }

    public void Open()
    {
        _connection.Open();
    }

    public void Dispose() { }
}
