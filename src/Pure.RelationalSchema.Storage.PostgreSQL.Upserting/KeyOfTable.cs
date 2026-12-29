using System.Collections;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Table;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

internal sealed record KeyOfTable : IEnumerable<IColumn>
{
    private readonly IEnumerable<IColumn> _key;

    private readonly ITable _table;

    public KeyOfTable(IEnumerable<IColumn> key, ITable table)
    {
        _key = key;
        _table = table;
    }

    public IEnumerator<IColumn> GetEnumerator()
    {
        IReadOnlySet<ColumnIdentity> columns = _table
            .Columns.Select(column => new ColumnIdentity(column))
            .ToHashSet();

        return _key.All(column => columns.Contains(new ColumnIdentity(column)))
            ? _key.GetEnumerator()
            : throw new ArgumentException(
                "A key column of upserted rows is not a column of their table."
            );
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
