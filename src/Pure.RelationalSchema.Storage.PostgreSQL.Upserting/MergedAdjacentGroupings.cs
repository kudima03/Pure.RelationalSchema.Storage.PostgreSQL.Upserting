using System.Collections;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.HashCodes;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

/// <summary>
/// Groupings in the supplied order, with every run of adjacent groupings of one table
/// (compared by <see cref="TableHash"/>) merged into one entry that holds their
/// elements in order. Groupings of one table separated by another table stay separate
/// entries.
/// </summary>
internal sealed record MergedAdjacentGroupings<TElement>
    : IEnumerable<KeyValuePair<ITable, IEnumerable<TElement>>>
{
    private readonly IEnumerable<IGrouping<ITable, TElement>> _groupings;

    public MergedAdjacentGroupings(IEnumerable<IGrouping<ITable, TElement>> groupings)
    {
        _groupings = groupings;
    }

    public IEnumerator<KeyValuePair<ITable, IEnumerable<TElement>>> GetEnumerator()
    {
        ITable? table = null;
        IEnumerable<TElement> elements = [];
        foreach (IGrouping<ITable, TElement> grouping in _groupings)
        {
            if (table == null)
            {
                table = grouping.Key;
            }
            else if (!new TableHash(table).SequenceEqual(new TableHash(grouping.Key)))
            {
                yield return new KeyValuePair<ITable, IEnumerable<TElement>>(
                    table,
                    elements
                );
                table = grouping.Key;
                elements = [];
            }

            elements = elements.Concat(grouping);
        }

        if (table != null)
        {
            yield return new KeyValuePair<ITable, IEnumerable<TElement>>(table, elements);
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
