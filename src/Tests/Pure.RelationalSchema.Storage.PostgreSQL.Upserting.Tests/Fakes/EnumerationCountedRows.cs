using System.Collections;
using Pure.RelationalSchema.Storage.Abstractions;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting.Tests.Fakes;

/// <summary>
/// Rows that report each time their enumeration starts.
/// </summary>
internal sealed record EnumerationCountedRows : IEnumerable<IRow>
{
    private readonly IEnumerable<IRow> _rows;

    private readonly Action _enumerated;

    public EnumerationCountedRows(IEnumerable<IRow> rows, Action enumerated)
    {
        _rows = rows;
        _enumerated = enumerated;
    }

    public IEnumerator<IRow> GetEnumerator()
    {
        _enumerated();
        return _rows.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
