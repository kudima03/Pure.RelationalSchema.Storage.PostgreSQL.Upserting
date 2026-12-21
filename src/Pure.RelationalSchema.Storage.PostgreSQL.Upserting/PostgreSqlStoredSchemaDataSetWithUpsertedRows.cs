using System.Collections;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Pure.Collections.Generic;
using Pure.Primitives.String.Operations;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Schema;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.HashCodes;
using Pure.RelationalSchema.Storage.Abstractions;
using Pure.RelationalSchema.Storage.PostgreSQL.Abstractions;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

public sealed record PostgreSqlStoredSchemaDataSetWithUpsertedRows
    : IPostgreSqlStoredSchemaDataSet
{
    private readonly IEnumerable<KeyValuePair<ITable, IStoredTableDataSet>> _runsDatasets;

    private readonly IReadOnlyDictionary<ITable, IStoredTableDataSet> _tablesDatasets;

    public PostgreSqlStoredSchemaDataSetWithUpsertedRows(
        IPostgreSqlStoredSchemaDataSet dataset,
        IEnumerable<IGrouping<ITable, IGrouping<IEnumerable<IColumn>, IRow>>> rows
    )
        : this(
            dataset.Schema,
            [
                .. new TableDataSetsOfRuns(
                    dataset,
                    new TrimmedHash(new HexString(new SchemaHash(dataset.Schema))),
                    new AdjacentTableUpsertsRuns(rows)
                ),
            ],
            dataset.Connection
        )
    { }

    private PostgreSqlStoredSchemaDataSetWithUpsertedRows(
        ISchema schema,
        IEnumerable<KeyValuePair<ITable, IStoredTableDataSet>> runsDatasets,
        IDbConnection connection
    )
    {
        _runsDatasets = runsDatasets;
        _tablesDatasets = new OrderedDictionary<
            IGrouping<ITable, IStoredTableDataSet>,
            ITable,
            IStoredTableDataSet
        >(
            new Lookup<
                KeyValuePair<ITable, IStoredTableDataSet>,
                ITable,
                IStoredTableDataSet
            >(runsDatasets, pair => pair.Key, pair => pair.Value, table => new TableHash(table)),
            group => group.Key,
            group => group.Last(),
            table => new TableHash(table)
        );
        Connection = connection;
        Schema = schema;
    }

    public IDbConnection Connection { get; }

    public IStoredTableDataSet this[ITable key] => _tablesDatasets[key];

    public IEnumerable<ITable> Keys => _runsDatasets.Select(pair => pair.Key);

    public IEnumerable<IStoredTableDataSet> Values =>
        _runsDatasets.Select(pair => pair.Value);

    public ISchema Schema { get; }

    public int Count => _runsDatasets.Count();

    public IEnumerator<KeyValuePair<ITable, IStoredTableDataSet>> GetEnumerator()
    {
        return _runsDatasets.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public bool ContainsKey(ITable key)
    {
        return _tablesDatasets.ContainsKey(key);
    }

    public bool Equals(PostgreSqlStoredSchemaDataSetWithUpsertedRows? other)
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

    public bool TryGetValue(
        ITable key,
        [MaybeNullWhen(false)] out IStoredTableDataSet value
    )
    {
        return _tablesDatasets.TryGetValue(key, out value);
    }

    [SuppressMessage(
        "CodeQuality",
        "IDE0051",
        Justification = "Replaces the generated PrintMembers, which reads the"
            + " properties and would describe the table datasets, whose members run"
            + " the upserts."
    )]
    private bool PrintMembers(StringBuilder builder)
    {
        throw new NotSupportedException();
    }
}
