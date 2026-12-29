using Pure.Primitives.Abstractions.String;
using Pure.RelationalSchema.Abstractions.Column;
using String = Pure.Primitives.String.String;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

/// <summary>
/// The quoted name of each of the columns, computed once per distinct column however
/// many times it is read.
/// </summary>
internal sealed record QuotedColumnNames
{
    private readonly IReadOnlyDictionary<ColumnIdentity, IString> _names;

    public QuotedColumnNames(IEnumerable<IColumn> columns)
        : this(
            columns
                .DistinctBy(column => new ColumnIdentity(column))
                .ToDictionary(
                    column => new ColumnIdentity(column),
                    IString (column) => new String(new QuotedColumnName(column).TextValue)
                )
        )
    { }

    private QuotedColumnNames(IReadOnlyDictionary<ColumnIdentity, IString> names)
    {
        _names = names;
    }

    public IString this[IColumn column] => _names[new ColumnIdentity(column)];
}
