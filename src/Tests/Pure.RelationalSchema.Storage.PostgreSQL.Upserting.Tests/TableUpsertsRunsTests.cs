using Npgsql;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.ColumnType;
using Pure.RelationalSchema.Storage.Abstractions;
using Pure.RelationalSchema.Storage.PostgreSQL.Upserting.Tests.Fakes;
using String = Pure.Primitives.String.String;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting.Tests;

using Column = Column.Column;
using Schema = Schema.Schema;
using Table = Table.Table;

public sealed record TableUpsertsRunsTests
{
    private static readonly IColumn Id = new Column(
        new String("Id"),
        new IntColumnType()
    );

    private static readonly ITable First = new Table(new String("First"), [Id], []);

    private static readonly ITable Second = new Table(new String("Second"), [Id], []);

    [Fact]
    public void MergesOnlyAdjacentGroupingsOfSameTable()
    {
        IGrouping<IEnumerable<IColumn>, IRow> a = new Upsert([Id]);
        IGrouping<IEnumerable<IColumn>, IRow> b = new Upsert([Id]);
        IGrouping<IEnumerable<IColumn>, IRow> c = new Upsert([Id]);
        IGrouping<IEnumerable<IColumn>, IRow> d = new Upsert([Id]);

        IEnumerable<IGrouping<ITable, IGrouping<IEnumerable<IColumn>, IRow>>> runs =
            new AdjacentTableUpsertsRuns(
                [
                    new TableUpserts(First, a),
                    new TableUpserts(First, b),
                    new TableUpserts(Second, c),
                    new TableUpserts(First, d),
                ]
            );

        Assert.Collection(
            runs,
            run =>
            {
                Assert.Same(First, run.Key);
                Assert.Collection(run, x => Assert.Same(a, x), x => Assert.Same(b, x));
            },
            run =>
            {
                Assert.Same(Second, run.Key);
                Assert.Same(c, Assert.Single(run));
            },
            run =>
            {
                Assert.Same(First, run.Key);
                Assert.Same(d, Assert.Single(run));
            }
        );
    }

    [Fact]
    public void AdjacentRunsEnumerateNonGenerically()
    {
        Assert.Equal(
            2,
            new NonGenericItems(
                new AdjacentTableUpsertsRuns(
                    [new TableUpserts(First), new TableUpserts(Second)]
                )
            ).Count()
        );
    }

    [Fact]
    public void RunEnumeratesUpsertsNonGenerically()
    {
        Assert.Equal(
            2,
            new NonGenericItems(
                new TableUpsertsRun(First, [new Upsert([Id]), new Upsert([Id])])
            ).Count()
        );
    }

    [Fact]
    public void TableDataSetsOfRunsEnumerateNonGenerically()
    {
        using NpgsqlConnection connection = new NpgsqlConnection();

        Assert.Equal(
            3,
            new NonGenericItems(
                new TableDataSetsOfRuns(
                    new FakeStoredSchemaDataSet(
                        new Schema(new String("Test"), [First, Second], []),
                        connection,
                        _ => []
                    ),
                    new String("schema"),
                    [
                        new TableUpserts(First),
                        new TableUpserts(Second),
                        new TableUpserts(First),
                    ]
                )
            ).Count()
        );
    }
}
