# Portfolio.Database

The schema of the `numismatist` Azure SQL database (`numismatist.database.windows.net`), kept as source code in an
SDK-style SQL project ([Microsoft.Build.Sql](https://learn.microsoft.com/sql/tools/sql-database-projects/sql-database-projects)).
It is the source of truth for tables, stored procedures, functions, users and role memberships.

```
dbo/Tables/             one CREATE TABLE per file
dbo/StoredProcedures/   one CREATE PROCEDURE per file
dbo/Views/              one CREATE VIEW per file
Scripts/                Script.PostDeployment.sql: reference data, run after every publish
Security/               Entra (managed identity) users, role memberships, and EXECUTE grants (Permissions.sql)
```

Write every object as a `CREATE` statement. When the project is published, it works out the `ALTER`s needed to bring the database in line.

## Prerequisites

- .NET SDK 10 or later
- SqlPackage: `dotnet tool install -g microsoft.sqlpackage`
- `az login` with an account that has rights on the database. Generating a report or script needs `VIEW DEFINITION`; publishing needs `db_owner` or the server's Entra admin.

## Build

```
dotnet build Portfolio.Database
```

The build checks every object and its references, and writes `bin/Debug/Portfolio.Database.dacpac`.

## See what would change

`numismatist.publish.xml` is the publish profile for the live database. It holds the target, and these settings:

- Database-level settings (ANSI options, snapshot isolation, MAXDOP, Query Store) are left alone; Azure manages them.
- Role memberships are kept exactly as listed in `Security/`.
- Objects that exist only in the database are never dropped.
- Publish stops before any change that would lose data.

```
set DACPAC=Portfolio.Database/bin/Debug/Portfolio.Database.dacpac
set PROFILE=Portfolio.Database/numismatist.publish.xml

# Summary of the changes (an XML report)
sqlpackage /Action:DeployReport /SourceFile:%DACPAC% /Profile:%PROFILE% /OutputPath:report.xml

# The exact T-SQL script that a publish would run (review it, or run it yourself)
sqlpackage /Action:Script /SourceFile:%DACPAC% /Profile:%PROFILE% /OutputPath:update.sql
```

## Deploy

```
sqlpackage /Action:Publish /SourceFile:%DACPAC% /Profile:%PROFILE%
```

Pass `/p:BlockOnPossibleDataLoss=false` or `/p:DropObjectsNotInSource=true` only after reviewing the script.

The same `.dacpac` can create a fresh copy of the database. Use `/TargetConnectionString` with a new database name, for example a local SQL Server or a dev database, instead of the profile.

## Refreshing from the live database

If someone changes the database directly (for example in SSMS), pull the changes back into the project:

```
sqlpackage /Action:Extract /SourceConnectionString:"Server=tcp:numismatist.database.windows.net,1433;Database=numismatist;Authentication=Active Directory Default;Encrypt=True" /TargetFile:extract /p:ExtractTarget=SchemaObjectType /p:IgnorePermissions=true /p:IgnoreUserLoginMappings=true
```

Copy the changed files from `extract/` into this folder, build, and commit.

## Not included

- **Most data.** Coin lookup rows (Denomination, Mint, GradingCompany, DollarType) and inventory are not scripted.
  The historical maps are the exception: `Scripts/Script.PostDeployment.sql` MERGEs every MapSource, MapType and Map row
  after each publish. To add or correct a map, edit that script, keeping existing ids, because pages link to `/map/{id}`.
- **Personal user accounts and their grants.** These are managed outside the project. A publish leaves them alone, because it never drops permissions or users that are missing from the project.
