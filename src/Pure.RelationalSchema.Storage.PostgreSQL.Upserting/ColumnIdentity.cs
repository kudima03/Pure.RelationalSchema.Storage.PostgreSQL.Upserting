using Pure.RelationalSchema.Abstractions.Column;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

/// <summary>
/// What <c>ColumnHash</c> is computed from: the name of a column and the name of its
/// type. Two columns have equal identities exactly when their hashes are equal, so
/// columns are compared without hashing them.
/// </summary>
internal readonly record struct ColumnIdentity(string Name, string TypeName)
{
    public ColumnIdentity(IColumn column)
        : this(column.Name.TextValue, column.Type.Name.TextValue) { }
}
