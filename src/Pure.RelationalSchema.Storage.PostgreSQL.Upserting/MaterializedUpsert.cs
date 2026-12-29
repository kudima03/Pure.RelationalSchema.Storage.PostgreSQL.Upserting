using System.Collections;
using Pure.Collections.Generic;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Storage.Abstractions;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

/// <summary>
/// An upsert that enumerates the rows of the supplied one once, on first access,
/// however many times its own rows are enumerated.
/// </summary>
internal sealed record MaterializedUpsert : IGrouping<IEnumerable<IColumn>, IRow>
{
    private readonly IEnumerable<IRow> _rows;

    public MaterializedUpsert(IGrouping<IEnumerable<IColumn>, IRow> upsert)
        : this(upsert.Key, new Array<IRow>(upsert)) { }

    private MaterializedUpsert(IEnumerable<IColumn> key, IEnumerable<IRow> rows)
    {
        Key = key;
        _rows = rows;
    }

    public IEnumerable<IColumn> Key { get; }

    public IEnumerator<IRow> GetEnumerator()
    {
        return _rows.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
