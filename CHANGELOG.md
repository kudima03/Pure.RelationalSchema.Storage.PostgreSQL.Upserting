# Changelog

All notable changes to `Pure.RelationalSchema.Storage.PostgreSQL.Upserting` are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0-preview.1.0.2] - 2026-12-29

### Changed

- Building the `MERGE` statement of a grouping hashes each distinct column once, whatever the number of rows, and enumerates the rows once. Previously the hash of a column was computed about 23 times for every cell, which took almost all of the time. Columns are told apart by name and type name, from which `ColumnHash` is computed; the statement text does not change.

## [0.1.0-preview.1.0.1] - 2026-12-28

### Fixed

- Rows of one grouping that list their cells in different orders are stored in the right columns. Previously the cells of each row were written in that row's own order under the column list of the first row, so values went into the wrong columns (silently, when the types were compatible), and the wrong stored row could be matched when a key column was among them.
- Rows of one grouping with cells for different columns throw `ArgumentException` before anything of the table's command is sent. Previously the command was sent and PostgreSQL rejected it with a `PostgresException` about the lengths of the lists.

## [0.1.0-preview.1.0.0] - 2026-12-21

### Changed

- **Breaking:** Moved to `Pure.RelationalSchema.HashCodes` 4.0.0, whose hash values differ from 3.4.0. The schema, table and column names derived from them change, so tables created under the old names are no longer found: recompute persisted hashes and rename or recreate the tables (see `Pure.RelationalSchema.Storage.PostgreSQL.Migration`). Every package that shares the tables (Creation, Querying, Insertion, Deletion, Updating) must use the same hash version.
- **Breaking:** Moved to `Pure.Collections.Generic` 0.1.0-preview.4.0.0: the indexer of the result throws `KeyNotFoundException` instead of `NotSupportedException` for a table that is not among the supplied groupings.
- **Breaking:** `ToString`, `GetHashCode` and `Equals` of `PostgreSqlStoredSchemaDataSetWithUpsertedRows` and of its table datasets (`dataSet[table]`) throw `NotSupportedException`. The generated `ToString` of a table dataset read its members and so ran the `MERGE` statements: string interpolation, logging or a debugger could upsert the rows. The members that run the statements are also hidden from the debugger.
- Updated the dependencies to `Pure.Primitives` 4.1.0, `Pure.Primitives.String.Operations` 2.0.0, `Pure.Primitives.Choices` 2.0.0, `Pure.Primitives.Switches` 3.0.0, `Pure.Linq.Conditions` 0.1.0-preview.1.0.0, `Pure.RelationalSchema` 3.0.0, `Pure.RelationalSchema.Storage.Abstractions` 0.1.0-preview.4.3.0 and `Pure.RelationalSchema.Storage.PostgreSQL.Abstractions` 0.1.0-preview.0.2.1.

### Fixed

- Several outer groupings for the same table no longer collide. Previously `this[]`, `ContainsKey`, `TryGetValue` and `Count` threw and enumeration exposed the table once per grouping (with `Pure.Collections.Generic` 0.1.0-preview.4.0.0 every member would have thrown `ArgumentException` and nothing would have been upserted). Groupings run in the supplied order. Adjacent groupings of a table are merged into one command, in which the later upsert wins for a row two upserts match. Groupings separated by another table stay separate entries with their own command, so an upsert that references rows of the table in between still works when the entries are read in order. The lookups (`this[]`, `ContainsKey`, `TryGetValue`) return a table dataset that runs all commands of that table in order, sharing them with the entries so each runs once.

## [0.1.0-preview.0.1.1] - 2026-12-10

### Changed

- Reading an upserted table asynchronously (`await foreach`, `ToArrayAsync`, …) now runs the `MERGE` command asynchronously when the connection is a `DbConnection` (such as `NpgsqlConnection`), on the first `MoveNextAsync`, and passes its `CancellationToken` to the command and to the wrapped dataset's enumerator. Over any other `IDbConnection` the command still runs synchronously.

### Fixed

- The upsert runs once whichever member reads the table first, synchronous or asynchronous. A run that fails or is cancelled is no longer remembered, so the next read runs the command again instead of rethrowing the first error.

## [0.1.0-preview.0.1.0] - 2026-11-19

### Added

- Row upserting: `PostgreSqlStoredSchemaDataSetWithUpsertedRows` wraps an `IPostgreSqlStoredSchemaDataSet` and lazily upserts rows grouped by table and by key columns. Each grouping becomes one `MERGE … USING (VALUES …) ON <key columns> WHEN MATCHED THEN UPDATE SET <other columns> WHEN NOT MATCHED THEN INSERT …` statement (`WHEN MATCHED THEN DO NOTHING` when the key covers every column), with every value cast to the PostgreSQL type of its column, and a table's statements run in the supplied order as one command. An empty key or a key column outside of the table throws `ArgumentException`; groupings without rows are skipped (their key is still checked), and embedded single quotes in values are escaped.
