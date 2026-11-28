# Dawwir — Database Setup

## Requirements

- .NET 10 SDK
- SQL Server
- Entity Framework Core 10.0.12
- SQL Server Management Studio (SSMS)

## Fresh Database Installation

1. Configure `ConnectionStrings:DefaultConnection` using User Secrets or environment variables.
2. Apply EF Core migrations using `Update-Database` in the Visual Studio Package Manager Console.
3. Execute `01-seed-data.sql` against the newly created database.
4. Optionally execute `02-demo-data.sql` to populate demonstration data.

## Seed Data

- 5 system and company roles
- 23 job categories
- 104 skills

## Demo Data

- 12 fictional companies
- 40 fictional job postings
- 40 job-category relationships
- 80 job-skill relationships

Demo data is optional and intended for demonstration and testing purposes.

## Migration Strategy

The project uses a consolidated EF Core initial migration:

`20261128134136_InitialCreate`

Previous migrations are preserved for historical reference in `docs/database/LegacyMigrations`.

The legacy `schema_create.sql` file is retained for historical reference and should not be executed alongside the new initial migration.

## Existing Databases

Back up the database and verify schema compatibility before registering the initial migration against an existing database.

Never manually modify migration history without validating the database schema.

## Security

Do not commit database credentials, JWT secrets, email passwords, personal user data, or database backups to the repository.

Demo user accounts are managed separately.