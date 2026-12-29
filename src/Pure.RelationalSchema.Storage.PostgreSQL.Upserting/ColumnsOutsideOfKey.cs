using System.Collections;
using Pure.RelationalSchema.Abstractions.Column;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

internal sealed record ColumnsOutsideOfKey : IEnumerable<IColumn>
{
    private readonly IEnumerable<IColumn> _columns;

    private readonly IEnumerable<IColumn> _key;

    public ColumnsOutsideOfKey(IEnumerable<IColumn> columns, IEnumerable<IColumn> key)
    {
        _columns = columns;
        _key = key;
    }

    public IEnumerator<IColumn> GetEnumerator()
    {
        IReadOnlySet<ColumnIdentity> key = _key
            .Select(column => new ColumnIdentity(column))
            .ToHashSet();

        return _columns
            .Where(column => !key.Contains(new ColumnIdentity(column)))
            .GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
