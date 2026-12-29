using System.Collections;
using Pure.Primitives.Abstractions.Char;
using Pure.Primitives.Abstractions.String;
using Pure.Primitives.String;
using Pure.Primitives.String.Operations;
using Char = Pure.Primitives.Char.Char;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

internal sealed record TypedLiteral : IString
{
    private readonly IString _value;

    private readonly IString _typeName;

    public TypedLiteral(IString value, IString typeName)
    {
        _value = value;
        _typeName = typeName;
    }

    public string TextValue =>
        new ConcatenatedString(
            new WrappedString(
                new SingleQuoteString(),
                new SingleQuoteEscapedString(_value)
            ),
            new ColonString(),
            new ColonString(),
            _typeName
        ).TextValue;

    public IEnumerator<IChar> GetEnumerator()
    {
        return TextValue.Select(x => new Char(x)).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
