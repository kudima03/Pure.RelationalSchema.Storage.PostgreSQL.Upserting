# Changelog

All notable changes to `Pure.RelationalSchema.Storage.PostgreSQL.Upserting` are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0-preview.0.1.1] - 2026-12-10

### Changed

- Reading an upserted table asynchronously (`await foreach`, `ToArrayAsync`, …) now runs the `MERGE` command asynchronously when the connection is a `DbConnection` (such as `NpgsqlConnection`), on the first `MoveNextAsync`, and passes its `CancellationToken` to the command and to the wrapped dataset's enumerator. Over any other `IDbConnection` the command still runs synchronously.

### Fixed

- The upsert runs once whichever member reads the table first, synchronous or asynchronous. A run that fails or is cancelled is no longer remembered, so the next read runs the command again instead of rethrowing the first error.

## [0.1.0-preview.0.1.0] - 2026-11-19

### Added

- Row upserting: `PostgreSqlStoredSchemaDataSetWithUpsertedRows` wraps an `IPostgreSqlStoredSchemaDataSet` and lazily upserts rows grouped by table and by key columns. Each grouping becomes one `MERGE … USING (VALUES …) ON <key columns> WHEN MATCHED THEN UPDATE SET <other columns> WHEN NOT MATCHED THEN INSERT …` statement (`WHEN MATCHED THEN DO NOTHING` when the key covers every column), with every value cast to the PostgreSQL type of its column, and a table's statements run in the supplied order as one command. An empty key or a key column outside of the table throws `ArgumentException`; groupings without rows are skipped (their key is still checked), and embedded single quotes in values are escaped.
