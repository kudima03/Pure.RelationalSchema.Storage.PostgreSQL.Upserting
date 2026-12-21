using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.ColumnType;
using Pure.RelationalSchema.Storage.Abstractions;
using Pure.RelationalSchema.Storage.PostgreSQL.Upserting.Tests.Fakes;
using String = Pure.Primitives.String.String;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting.Tests;

using Column = Column.Column;
using Table = Table.Table;

public sealed record MergedAdjacentGroupingsTests
{
    private static readonly IColumn Id = new Column(new String("Id"), new IntColumnType());

    private static readonly ITable Users = new Table(new String("Users"), [Id], []);

    private static readonly ITable Orders = new Table(new String("Orders"), [Id], []);

    [Fact]
    public void YieldsNothingWithoutGroupings()
    {
        Assert.Empty(Merged());
    }

    [Fact]
    public void KeepsSingleGrouping()
    {
        Upsert upsert = new Upsert([Id]);

        KeyValuePair<ITable, IEnumerable<IGrouping<IEnumerable<IColumn>, IRow>>> entry =
            Assert.Single(Merged(new TableUpserts(Users, upsert)));

        Assert.Same(Users, entry.Key);
        Assert.Same(upsert, Assert.Single(entry.Value));
    }

    [Fact]
    public void MergesAdjacentGroupingsOfOneTableInOrder()
    {
        Upsert first = new Upsert([Id]);
        Upsert second = new Upsert([Id]);
        Upsert third = new Upsert([Id]);

        KeyValuePair<ITable, IEnumerable<IGrouping<IEnumerable<IColumn>, IRow>>> entry =
            Assert.Single(
                Merged(
                    new TableUpserts(Users, first, second),
                    new TableUpserts(Users, third)
                )
            );

        Assert.Collection(
            entry.Value,
            upsert => Assert.Same(first, upsert),
            upsert => Assert.Same(second, upsert),
            upsert => Assert.Same(third, upsert)
        );
    }

    [Fact]
    public void MergesTablesEqualByHash()
    {
        ITable sameUsers = new Table(new String("Users"), [Id], []);

        KeyValuePair<ITable, IEnumerable<IGrouping<IEnumerable<IColumn>, IRow>>> entry =
            Assert.Single(
                Merged(
                    new TableUpserts(Users, new Upsert([Id])),
                    new TableUpserts(sameUsers, new Upsert([Id]))
                )
            );

        Assert.Same(Users, entry.Key);
        Assert.Equal(2, entry.Value.Count());
    }

    [Fact]
    public void KeepsGroupingsSeparatedByAnotherTableApart()
    {
        Upsert first = new Upsert([Id]);
        Upsert between = new Upsert([Id]);
        Upsert last = new Upsert([Id]);

        Assert.Collection(
            Merged(
                new TableUpserts(Users, first),
                new TableUpserts(Orders, between),
                new TableUpserts(Users, last)
            ),
            entry =>
            {
                Assert.Same(Users, entry.Key);
                Assert.Same(first, Assert.Single(entry.Value));
            },
            entry =>
            {
                Assert.Same(Orders, entry.Key);
                Assert.Same(between, Assert.Single(entry.Value));
            },
            entry =>
            {
                Assert.Same(Users, entry.Key);
                Assert.Same(last, Assert.Single(entry.Value));
            }
        );
    }

    [Fact]
    public void NonGenericEnumerationYieldsEveryEntry()
    {
        Assert.Equal(
            2,
            new NonGenericItems(
                Merged(
                    new TableUpserts(Users, new Upsert([Id])),
                    new TableUpserts(Orders, new Upsert([Id]))
                )
            ).Count()
        );
    }

    private static MergedAdjacentGroupings<IGrouping<IEnumerable<IColumn>, IRow>> Merged(
        params IEnumerable<TableUpserts> groupings
    )
    {
        return new MergedAdjacentGroupings<IGrouping<IEnumerable<IColumn>, IRow>>(
            groupings
        );
    }
}
