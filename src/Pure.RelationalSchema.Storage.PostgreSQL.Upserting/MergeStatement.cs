using System.Collections;
using Pure.Linq.Conditions;
using Pure.Primitives.Abstractions.Char;
using Pure.Primitives.Abstractions.String;
using Pure.Primitives.Choices.String;
using Pure.Primitives.String;
using Pure.Primitives.String.Operations;
using Pure.RelationalSchema.Abstractions.Column;
using Pure.RelationalSchema.Abstractions.Table;
using Pure.RelationalSchema.HashCodes;
using Pure.RelationalSchema.Storage.Abstractions;
using Char = Pure.Primitives.Char.Char;
using String = Pure.Primitives.String.String;

namespace Pure.RelationalSchema.Storage.PostgreSQL.Upserting;

internal sealed record MergeStatement : IString
{
    private readonly IString _tableName;

    private readonly IString _schemaName;

    private readonly IEnumerable<IColumn> _key;

    private readonly IEnumerable<IRow> _rows;

    private readonly IString _target;

    private readonly IString _source;

    public MergeStatement(
        ITable table,
        IString schemaName,
        IGrouping<IEnumerable<IColumn>, IRow> rows
    )
        : this(
            new HexString(new TableHash(table)),
            schemaName,
            new KeyOfTable(new NonEmptyKey(rows.Key), table),
            rows
        )
    { }

    public MergeStatement(
        IString tableName,
        IString schemaName,
        IEnumerable<IColumn> key,
        IEnumerable<IRow> rows
    )
        : this(
            tableName,
            schemaName,
            key,
            rows,
            new String("t"),
            new String("s")
        )
    { }

    private MergeStatement(
        IString tableName,
        IString schemaName,
        IEnumerable<IColumn> key,
        IEnumerable<IRow> rows,
        IString target,
        IString source
    )
    {
        _tableName = tableName;
        _schemaName = schemaName;
        _key = key;
        _rows = rows;
        _target = target;
        _source = source;
    }

    public string TextValue
    {
        get
        {
            IReadOnlyCollection<IRow> rows = [.. _rows];

            return Text(rows, [.. new ColumnsOfRows(rows)], [.. _key]);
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

    private string Text(
        IReadOnlyCollection<IRow> rows,
        IReadOnlyCollection<IColumn> columns,
        IReadOnlyCollection<IColumn> key
    )
    {
        QuotedColumnNames names = new QuotedColumnNames(columns.Concat(key));
        IReadOnlyCollection<IString> typeNames =
        [
            .. columns.Select(column => new String(
                new PostgreSqlColumnTypeName(column.Type).TextValue
            )),
        ];

        return new ConcatenatedString(
            new WhitespaceJoinedString(
                new String("MERGE INTO"),
                new JoinedString(
                    new DotString(),
                    [
                        new WrappedString(
                            new DoubleQuoteString(),
                            new TrimmedHash(_schemaName)
                        ),
                        new WrappedString(
                            new DoubleQuoteString(),
                            new TrimmedHash(_tableName)
                        ),
                    ]
                ),
                new String("AS"),
                _target,
                new String("USING"),
                new WrappedString(
                    new LeftRoundBracketString(),
                    new WhitespaceJoinedString(
                        new String("VALUES"),
                        new JoinedString(
                            new ConcatenatedString(
                                new CommaString(),
                                new WhitespaceString()
                            ),
                            new CellsInColumnOrder(rows, columns).Select(
                                cells => new WrappedString(
                                    new LeftRoundBracketString(),
                                    new JoinedString(
                                        new ConcatenatedString(
                                            new CommaString(),
                                            new WhitespaceString()
                                        ),
                                        cells.Zip(
                                            typeNames,
                                            (cell, typeName) => new TypedLiteral(
                                                cell.Value.Value,
                                                typeName
                                            )
                                        )
                                    ),
                                    new RightRoundBracketString()
                                )
                            )
                        )
                    ),
                    new RightRoundBracketString()
                ),
                new String("AS"),
                new ConcatenatedString(
                    _source,
                    new WrappedString(
                        new LeftRoundBracketString(),
                        new JoinedString(
                            new ConcatenatedString(
                                new CommaString(),
                                new WhitespaceString()
                            ),
                            columns.Select(column => names[column])
                        ),
                        new RightRoundBracketString()
                    )
                ),
                new String("ON"),
                new JoinedString(
                    new WrappedString(new WhitespaceString(), new String("AND")),
                    key.Select(column => new WhitespaceJoinedString(
                        new AliasedColumnName(_target, names[column]),
                        new EqualsSignString(),
                        new AliasedColumnName(_source, names[column])
                    ))
                ),
                new String("WHEN MATCHED THEN"),
                new StringChoice(
                    new EmptyCondition<IColumn>(new ColumnsOutsideOfKey(columns, key)),
                    new String("DO NOTHING"),
                    new WhitespaceJoinedString(
                        new String("UPDATE SET"),
                        new JoinedString(
                            new ConcatenatedString(
                                new CommaString(),
                                new WhitespaceString()
                            ),
                            new ColumnsOutsideOfKey(columns, key).Select(
                                column => new WhitespaceJoinedString(
                                    names[column],
                                    new EqualsSignString(),
                                    new AliasedColumnName(_source, names[column])
                                )
                            )
                        )
                    )
                ),
                new String("WHEN NOT MATCHED THEN INSERT"),
                new WrappedString(
                    new LeftRoundBracketString(),
                    new JoinedString(
                        new ConcatenatedString(new CommaString(), new WhitespaceString()),
                        columns.Select(column => names[column])
                    ),
                    new RightRoundBracketString()
                ),
                new String("VALUES"),
                new WrappedString(
                    new LeftRoundBracketString(),
                    new JoinedString(
                        new ConcatenatedString(new CommaString(), new WhitespaceString()),
                        columns.Select(column => new AliasedColumnName(
                            _source,
                            names[column]
                        ))
                    ),
                    new RightRoundBracketString()
                )
            ),
            new SemicolonString()
        ).TextValue;
    }
}
