using System.Collections;
using Pure.Primitives.Abstractions.Char;
using Pure.Primitives.Abstractions.String;
using Pure.Primitives.String;
using Pure.Primitives.String.Operations;
using Char = Pure.Primitives.Char.Char;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

internal sealed record AliasedColumnName : IString
{
    private readonly IString _alias;

    private readonly IString _quotedName;

    public AliasedColumnName(IString alias, IString quotedName)
    {
        _alias = alias;
        _quotedName = quotedName;
    }

    public string TextValue =>
        new ConcatenatedString(_alias, new DotString(), _quotedName).TextValue;

    public IEnumerator<IChar> GetEnumerator()
    {
        return TextValue.Select(x => new Char(x)).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
