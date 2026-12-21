using System.Collections;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.HashCodes;
using Pure.RelationalSchema.Storage.Abstractions;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

/// <summary>
/// The groupings of tables in the supplied order, with every run of adjacent
/// groupings of the same table (by <see cref="TableHash"/>) merged into one grouping
/// whose upserts are those of the run, in order. Groupings of a table that are
/// separated by another table stay separate.
/// </summary>
internal sealed record AdjacentTableUpsertsRuns
    : IEnumerable<IGrouping<ITable, IGrouping<IEnumerable<IColumn>, IRow>>>
{
    private readonly IEnumerable<
        IGrouping<ITable, IGrouping<IEnumerable<IColumn>, IRow>>
    > _groupings;

    public AdjacentTableUpsertsRuns(
        IEnumerable<IGrouping<ITable, IGrouping<IEnumerable<IColumn>, IRow>>> groupings
    )
    {
        _groupings = groupings;
    }

    public IEnumerator<
        IGrouping<ITable, IGrouping<IEnumerable<IColumn>, IRow>>
    > GetEnumerator()
    {
        return _groupings
            .Aggregate(
                Array.Empty<IGrouping<ITable, IGrouping<IEnumerable<IColumn>, IRow>>>(),
                (runs, grouping) =>
                    runs.Length > 0
                    && new TableHash(runs[^1].Key).SequenceEqual(
                        new TableHash(grouping.Key)
                    )
                        ?
                        [
                            .. runs[..^1],
                            new TableUpsertsRun(runs[^1].Key, runs[^1].Concat(grouping)),
                        ]
                        : [.. runs, grouping]
            )
            .AsEnumerable()
            .GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
