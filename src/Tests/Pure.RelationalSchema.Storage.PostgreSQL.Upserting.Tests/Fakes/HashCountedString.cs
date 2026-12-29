using System.Collections;
using System.Diagnostics;
using Pure.HashCodes;
using Pure.Primitives.Abstractions.Char;
using Pure.Primitives.Abstractions.String;
using Char = Pure.Primitives.Char.Char;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting.Tests.Fakes;

/// <summary>
/// A string that reports each time its text is read to be hashed; reads that compare
/// or print the text are not reported.
/// </summary>
internal sealed record HashCountedString : IString
{
    private readonly Action _hashed;

    public HashCountedString(string value, Action hashed)
    {
        TextValue = value;
        _hashed = hashed;
    }

    public string TextValue
    {
        get
        {
            if (
                new StackTrace()
                    .GetFrames()
                    .Any(frame =>
                        frame.GetMethod()?.DeclaringType?.Assembly
                        == typeof(DeterminedHash).Assembly
                    )
            )
            {
                _hashed();
            }

            return field;
        }
    }

    public IEnumerator<IChar> GetEnumerator()
    {
        return TextValue.Select(x => new Char(x)).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
