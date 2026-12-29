using System.Collections;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Pure.Collections.Generic;
using Pure.Primitives.Abstractions.String;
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
    private readonly IReadOnlyCollection<KeyValuePair<ITable, IStoredTableDataSet>> _runs;

    private readonly IReadOnlyDictionary<ITable, IStoredTableDataSet> _tablesDatasets;

    public PostgreSqlStoredSchemaDataSetWithUpsertedRows(
        IPostgreSqlStoredSchemaDataSet dataset,
        IEnumerable<IGrouping<ITable, IGrouping<IEnumerable<IColumn>, IRow>>> rows
    )
        : this(
            dataset,
            new TrimmedHash(new HexString(new SchemaHash(dataset.Schema))),
            rows
        )
    { }

    private PostgreSqlStoredSchemaDataSetWithUpsertedRows(
        IPostgreSqlStoredSchemaDataSet dataset,
        IString schemaName,
        IEnumerable<IGrouping<ITable, IGrouping<IEnumerable<IColumn>, IRow>>> rows
    )
        : this(
            dataset,
            [
                .. new MergedAdjacentGroupings<IGrouping<IEnumerable<IColumn>, IRow>>(
                    rows
                ).Select(run => new KeyValuePair<ITable, OnceExecutedStatements>(
                    run.Key,
                    new OnceExecutedStatements(
                        dataset.Connection,
                        run.Value
                            // The key is checked even when the grouping has no rows.
                            .Where(upsert =>
                                new KeyOfTable(
                                    new NonEmptyKey(upsert.Key),
                                    dataset[run.Key].TableSchema
                                ).Any()
                            )
                            .Select(upsert => new MaterializedUpsert(upsert))
                            .Where(upsert => upsert.Any())
                            .Select(upsert => new MergeStatement(
                                dataset[run.Key].TableSchema,
                                schemaName,
                                upsert
                            ))
                    )
                )),
            ]
        )
    { }

    private PostgreSqlStoredSchemaDataSetWithUpsertedRows(
        IPostgreSqlStoredSchemaDataSet dataset,
        IReadOnlyCollection<KeyValuePair<ITable, OnceExecutedStatements>> runs
    )
        : this(
            dataset.Schema,
            [
                .. runs.Select(run => new KeyValuePair<ITable, IStoredTableDataSet>(
                    run.Key,
                    new PostgreSqlStoredTableDataSetWithUpsertedRows(
                        dataset[run.Key],
                        [run.Value]
                    )
                )),
            ],
            new OrderedDictionary<
                KeyValuePair<ITable, IStoredTableDataSet>,
                ITable,
                IStoredTableDataSet
            >(
                [
                    .. new Lookup<
                        KeyValuePair<ITable, OnceExecutedStatements>,
                        ITable,
                        OnceExecutedStatements
                    >(
                        runs,
                        run => run.Key,
                        run => run.Value,
                        table => new TableHash(table)
                    ).Select(table => new KeyValuePair<ITable, IStoredTableDataSet>(
                        table.Key,
                        new PostgreSqlStoredTableDataSetWithUpsertedRows(
                            dataset[table.Key],
                            [.. table]
                        )
                    )),
                ],
                pair => pair.Key,
                pair => pair.Value,
                table => new TableHash(table)
            ),
            dataset.Connection
        )
    { }

    private PostgreSqlStoredSchemaDataSetWithUpsertedRows(
        ISchema schema,
        IReadOnlyCollection<KeyValuePair<ITable, IStoredTableDataSet>> runs,
        IReadOnlyDictionary<ITable, IStoredTableDataSet> tablesDatasets,
        IDbConnection connection
    )
    {
        _runs = runs;
        _tablesDatasets = tablesDatasets;
        Connection = connection;
        Schema = schema;
    }

    public IDbConnection Connection { get; }

    public IStoredTableDataSet this[ITable key] => _tablesDatasets[key];

    public IEnumerable<ITable> Keys => _runs.Select(run => run.Key);

    public IEnumerable<IStoredTableDataSet> Values =>
        _runs.Select(run => run.Value);

    public ISchema Schema { get; }

    public int Count => _runs.Count;

    public IEnumerator<KeyValuePair<ITable, IStoredTableDataSet>> GetEnumerator()
    {
        return _runs.GetEnumerator();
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
