using System.Collections;
using Pure.Primitives.Abstractions.String;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.HashCodes;
using Pure.RelationalSchema.Storage.Abstractions;
using Pure.RelationalSchema.Storage.PostgreSQL.Abstractions;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

/// <summary>
/// One upserting table dataset per run of groupings, in the supplied order. The
/// dataset of a run wraps the dataset of the previous run of the same table (the
/// wrapped table dataset for its first run), so reading it runs the earlier runs of
/// its table first. Every enumeration creates new datasets: enumerate it once.
/// </summary>
internal sealed record TableDataSetsOfRuns
    : IEnumerable<KeyValuePair<ITable, IStoredTableDataSet>>
{
    private readonly IPostgreSqlStoredSchemaDataSet _dataSet;

    private readonly IString _schemaName;

    private readonly IEnumerable<
        IGrouping<ITable, IGrouping<IEnumerable<IColumn>, IRow>>
    > _runs;

    public TableDataSetsOfRuns(
        IPostgreSqlStoredSchemaDataSet dataSet,
        IString schemaName,
        IEnumerable<IGrouping<ITable, IGrouping<IEnumerable<IColumn>, IRow>>> runs
    )
    {
        _dataSet = dataSet;
        _schemaName = schemaName;
        _runs = runs;
    }

    public IEnumerator<KeyValuePair<ITable, IStoredTableDataSet>> GetEnumerator()
    {
        return _runs
            .Aggregate(
                Array.Empty<KeyValuePair<ITable, IStoredTableDataSet>>(),
                (dataSets, run) =>
                    [
                        .. dataSets,
                        new KeyValuePair<ITable, IStoredTableDataSet>(
                            run.Key,
                            new PostgreSqlStoredTableDataSetWithUpsertedRows(
                                dataSets
                                    .Where(pair =>
                                        new TableHash(pair.Key).SequenceEqual(
                                            new TableHash(run.Key)
                                        )
                                    )
                                    .Select(pair => pair.Value)
                                    .Prepend(_dataSet[run.Key])
                                    .Last(),
                                _dataSet.Connection,
                                _schemaName,
                                run
                            )
                        ),
                    ]
            )
            .AsEnumerable()
            .GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
