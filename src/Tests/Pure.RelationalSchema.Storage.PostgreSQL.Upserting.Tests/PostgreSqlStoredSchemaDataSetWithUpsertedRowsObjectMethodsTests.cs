using System.Diagnostics;
using System.Reflection;
using System.Text;
using Pure.Collections.Generic;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.HashCodes;
using Pure.RelationalSchema.Storage.Abstractions;
using Pure.RelationalSchema.Storage.PostgreSQL.Upserting.Tests.Fakes;
using String = Pure.Primitives.String.String;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting.Tests;

public sealed record PostgreSqlStoredSchemaDataSetWithUpsertedRowsObjectMethodsTests
    : IAsyncLifetime,
        IDisposable
{
    private DatabaseFixture? _fixture;

    [Fact]
    public void SchemaDataSetThrowsOnToStringWithoutUpserting()
    {
        PostgreSqlStoredSchemaDataSetWithUpsertedRows dataSet = RenamingAlice();

        _ = Assert.Throws<NotSupportedException>(dataSet.ToString);
        AssertAliceUnchanged();
    }

    [Fact]
    public void SchemaDataSetThrowsOnInterpolationWithoutUpserting()
    {
        PostgreSqlStoredSchemaDataSetWithUpsertedRows dataSet = RenamingAlice();

        _ = Assert.Throws<NotSupportedException>(() => $"{dataSet}");
        AssertAliceUnchanged();
    }

    [Fact]
    public void SchemaDataSetThrowsOnGetHashCodeWithoutUpserting()
    {
        PostgreSqlStoredSchemaDataSetWithUpsertedRows dataSet = RenamingAlice();

        _ = Assert.Throws<NotSupportedException>(() => dataSet.GetHashCode());
        AssertAliceUnchanged();
    }

    [Fact]
    public void SchemaDataSetThrowsOnEqualsWithoutUpserting()
    {
        PostgreSqlStoredSchemaDataSetWithUpsertedRows dataSet = RenamingAlice();

        _ = Assert.Throws<NotSupportedException>(() => dataSet.Equals(RenamingAlice()));
        AssertAliceUnchanged();
    }

    [Fact]
    public void SchemaDataSetThrowsOnEqualsWithItself()
    {
        PostgreSqlStoredSchemaDataSetWithUpsertedRows dataSet = RenamingAlice();

        _ = Assert.Throws<NotSupportedException>(() => dataSet.Equals(dataSet));
    }

    [Fact]
    public void SchemaDataSetThrowsOnEqualsWithNull()
    {
        _ = Assert.Throws<NotSupportedException>(() => RenamingAlice().Equals(null));
    }

    [Fact]
    public void SchemaDataSetThrowsOnEqualsWithAnotherType()
    {
        _ = Assert.Throws<NotSupportedException>(() =>
            RenamingAlice().Equals(new object())
        );
    }

    [Fact]
    public void SchemaDataSetThrowsOnPrintMembersWithoutUpserting()
    {
        PostgreSqlStoredSchemaDataSetWithUpsertedRows dataSet = RenamingAlice();

        AssertPrintMembersThrows(dataSet);
        AssertAliceUnchanged();
    }

    [Fact]
    public void TableDataSetThrowsOnToStringWithoutUpserting()
    {
        IStoredTableDataSet tableDataSet = RenamingAlice()[_fixture!.Users];

        _ = Assert.Throws<NotSupportedException>(tableDataSet.ToString);
        AssertAliceUnchanged();
    }

    [Fact]
    public void TableDataSetThrowsOnInterpolationWithoutUpserting()
    {
        IStoredTableDataSet tableDataSet = RenamingAlice()[_fixture!.Users];

        _ = Assert.Throws<NotSupportedException>(() => $"{tableDataSet}");
        AssertAliceUnchanged();
    }

    [Fact]
    public void TableDataSetThrowsOnGetHashCodeWithoutUpserting()
    {
        IStoredTableDataSet tableDataSet = RenamingAlice()[_fixture!.Users];

        _ = Assert.Throws<NotSupportedException>(() => tableDataSet.GetHashCode());
        AssertAliceUnchanged();
    }

    [Fact]
    public void TableDataSetThrowsOnEqualsWithoutUpserting()
    {
        IStoredTableDataSet tableDataSet = RenamingAlice()[_fixture!.Users];

        _ = Assert.Throws<NotSupportedException>(() =>
            tableDataSet.Equals(RenamingAlice()[_fixture.Users])
        );
        AssertAliceUnchanged();
    }

    [Fact]
    public void TableDataSetThrowsOnTypedEqualsWithoutUpserting()
    {
        PostgreSqlStoredTableDataSetWithUpsertedRows tableDataSet = TableDataSet();

        _ = Assert.Throws<NotSupportedException>(() =>
            tableDataSet.Equals(TableDataSet())
        );
        AssertAliceUnchanged();
    }

    [Fact]
    public void TableDataSetThrowsOnEqualsWithItself()
    {
        IStoredTableDataSet tableDataSet = RenamingAlice()[_fixture!.Users];

        _ = Assert.Throws<NotSupportedException>(() => tableDataSet.Equals(tableDataSet));
    }

    [Fact]
    public void TableDataSetThrowsOnEqualsWithNull()
    {
        _ = Assert.Throws<NotSupportedException>(() =>
            RenamingAlice()[_fixture!.Users].Equals(null)
        );
    }

    [Fact]
    public void TableDataSetThrowsOnEqualsWithAnotherType()
    {
        _ = Assert.Throws<NotSupportedException>(() =>
            RenamingAlice()[_fixture!.Users].Equals(new object())
        );
    }

    [Fact]
    public void TableDataSetThrowsOnPrintMembersWithoutUpserting()
    {
        IStoredTableDataSet tableDataSet = RenamingAlice()[_fixture!.Users];

        AssertPrintMembersThrows(tableDataSet);
        AssertAliceUnchanged();
    }

    [Theory]
    [InlineData(nameof(IStoredTableDataSet.TableSchema))]
    [InlineData(nameof(IStoredTableDataSet.ElementType))]
    [InlineData(nameof(IStoredTableDataSet.Expression))]
    [InlineData(nameof(IStoredTableDataSet.Provider))]
    public void TableDataSetHidesUpsertingPropertyFromDebugger(string property)
    {
        Assert.Equal(
            DebuggerBrowsableState.Never,
            typeof(PostgreSqlStoredTableDataSetWithUpsertedRows)
                .GetProperty(property)!
                .GetCustomAttribute<DebuggerBrowsableAttribute>()!
                .State
        );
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
        _fixture.Seed(_fixture.Users, ["1", "Alice", "30", "true"]);
        return Task.CompletedTask;
    }

    private static void AssertPrintMembersThrows(object dataSet)
    {
        MethodInfo printMembers = dataSet
            .GetType()
            .GetMethod("PrintMembers", BindingFlags.Instance | BindingFlags.NonPublic)!;

        TargetInvocationException exception = Assert.Throws<TargetInvocationException>(
            () => printMembers.Invoke(dataSet, [new StringBuilder()])
        );
        _ = Assert.IsType<NotSupportedException>(exception.InnerException);
    }

    private void AssertAliceUnchanged()
    {
        Assert.Equal(["1|Alice|30|true"], _fixture!.Stored(_fixture.Users));
    }

    private PostgreSqlStoredTableDataSetWithUpsertedRows TableDataSet()
    {
        return Assert.IsType<PostgreSqlStoredTableDataSetWithUpsertedRows>(
            RenamingAlice()[_fixture!.Users]
        );
    }

    private PostgreSqlStoredSchemaDataSetWithUpsertedRows RenamingAlice()
    {
        return new PostgreSqlStoredSchemaDataSetWithUpsertedRows(
            new FakeStoredSchemaDataSet(_fixture!.Schema, _fixture.Connection, _ => []),
            [
                new TableUpserts(
                    _fixture.Users,
                    new Upsert(
                        [_fixture.Id],
                        new Row(
                            new Dictionary<KeyValuePair<IColumn, ICell>, IColumn, ICell>(
                                [
                                    Cell(_fixture.Id, "1"),
                                    Cell(_fixture.Name, "Renamed"),
                                    Cell(_fixture.Age, "30"),
                                    Cell(_fixture.Active, "true"),
                                ],
                                cell => cell.Key,
                                cell => cell.Value,
                                column => new ColumnHash(column)
                            )
                        )
                    )
                ),
            ]
        );
    }

    private static KeyValuePair<IColumn, ICell> Cell(IColumn column, string value)
    {
        return new KeyValuePair<IColumn, ICell>(column, new Cell(new String(value)));
    }
}
