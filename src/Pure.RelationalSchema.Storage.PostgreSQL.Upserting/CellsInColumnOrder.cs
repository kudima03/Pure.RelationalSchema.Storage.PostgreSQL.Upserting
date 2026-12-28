using System.Collections;
using Pure.Collections.Generic;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.HashCodes;
using Pure.RelationalSchema.Storage.Abstractions;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

/// <summary>
/// The cells of each row in the order of the columns, whatever order the row itself
/// lists them in. A row without a cell for one of the columns throws
/// <see cref="ArgumentException"/> when its cells are enumerated.
/// </summary>
internal sealed record CellsInColumnOrder
    : IEnumerable<IEnumerable<KeyValuePair<IColumn, ICell>>>
{
    private readonly IEnumerable<IRow> _rows;

    private readonly IEnumerable<IColumn> _columns;

    public CellsInColumnOrder(IEnumerable<IRow> rows, IEnumerable<IColumn> columns)
    {
        _rows = rows;
        _columns = columns;
    }

    public IEnumerator<IEnumerable<KeyValuePair<IColumn, ICell>>> GetEnumerator()
    {
        IReadOnlyCollection<IColumn> columns = [.. _columns];

        return _rows.Select(row => Cells(row, columns)).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private static IEnumerable<KeyValuePair<IColumn, ICell>> Cells(
        IRow row,
        IEnumerable<IColumn> columns
    )
    {
        IReadOnlyDictionary<IColumn, ICell> cells = new Dictionary<
            KeyValuePair<IColumn, ICell>,
            IColumn,
            ICell
        >(row.Cells, cell => cell.Key, cell => cell.Value, column => new ColumnHash(column));

        return columns.Select(column =>
            cells.TryGetValue(column, out ICell? cell)
                ? new KeyValuePair<IColumn, ICell>(column, cell)
                : throw new ArgumentException(
                    "An upserted row has no cell for a column of another row of its"
                        + " grouping."
                )
        );
    }
}
