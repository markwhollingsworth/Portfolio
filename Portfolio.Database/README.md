# Portfolio.Database

The schema of the `numismatist` Azure SQL database (`numismatist.database.windows.net`), kept as source code in an
SDK-style SQL project ([Microsoft.Build.Sql](https://learn.microsoft.com/sql/tools/sql-database-projects/sql-database-projects)).
It is the source of truth for tables, stored procedures, functions, users and role memberships.

```
dbo/Tables/             one CREATE TABLE per file
dbo/StoredProcedures/   one CREATE PROCEDURE per file
Security/               Entra (managed identity) users and their role memberships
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

```
set CS="Server=tcp:numismatist.database.windows.net,1433;Database=numismatist;Authentication=Active Directory Default;Encrypt=True"

# Summary of the changes (an XML report)
sqlpackage /Action:DeployReport /SourceFile:Portfolio.Database/bin/Debug/Portfolio.Database.dacpac /TargetConnectionString:%CS% /OutputPath:report.xml

# The exact T-SQL script that a publish would run (review it, or run it yourself)
sqlpackage /Action:Script /SourceFile:Portfolio.Database/bin/Debug/Portfolio.Database.dacpac /TargetConnectionString:%CS% /OutputPath:update.sql
```

## Deploy

```
sqlpackage /Action:Publish /SourceFile:Portfolio.Database/bin/Debug/Portfolio.Database.dacpac /TargetConnectionString:%CS%
```

By default, publish never drops objects that exist in the database but not in the project, and it stops before any change that would lose data. Pass `/p:BlockOnPossibleDataLoss=false` or `/p:DropObjectsNotInSource=true` only after reviewing the script.

The same `.dacpac` can create a fresh copy of the database. Point `/TargetConnectionString` at a new database name, for example a local SQL Server or a dev database.

## Refreshing from the live database

If someone changes the database directly (for example in SSMS), pull the changes back into the project:

```
sqlpackage /Action:Extract /SourceConnectionString:%CS% /TargetFile:extract /p:ExtractTarget=SchemaObjectType /p:IgnorePermissions=true /p:IgnoreUserLoginMappings=true
```

Copy the changed files from `extract/` into this folder, build, and commit.

## Not included

- **Data.** Lookup rows (Denomination, Mint, GradingCompany, DollarType) and inventory are not scripted.
- **Permissions (GRANTs) and personal user accounts.** These are managed outside the project.
