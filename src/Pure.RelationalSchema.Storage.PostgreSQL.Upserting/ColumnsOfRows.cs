using System.Collections;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Storage.Abstractions;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

internal sealed record ColumnsOfRows : IEnumerable<IColumn>
{
    private readonly IEnumerable<IRow> _rows;

    public ColumnsOfRows(IEnumerable<IRow> rows)
    {
        _rows = rows;
    }

    public IEnumerator<IColumn> GetEnumerator()
    {
        return _rows
            .SelectMany(row => row.Cells.Keys)
            .DistinctBy(column => new ColumnIdentity(column))
            .GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
