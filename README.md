# AutoSysAdmin

An ASP.NET Core MVC project for experimenting with system-administration tools. The current solution is organized into Core, Application, Infrastructure, and Web projects.

## Features represented in the source

- File browsing and file operations within a configured storage root.
- Password-based file encryption and decryption operations.
- Log analysis using a supplied regular-expression pattern.
- Operation logging and scheduled-task services.
- Entity Framework Core persistence and Hangfire SQL Server integration.

These capabilities are based on the services and controllers present in the repository. They have not been independently tested or security-reviewed. Do not treat this project as a security product or expose it to untrusted users.

## Technology

- C# and ASP.NET Core 10 MVC
- Entity Framework Core and SQL Server
- Hangfire with SQL Server storage

## Configuration

The web project reads database settings named `DefaultConnection` and `HangfireConnection`, and file storage configuration under `FileStorage:RootPath`. Supply local values through user secrets or an untracked local settings file. Never commit passwords, connection strings, or encryption passwords.

At startup, the web project applies EF Core migrations to the configured application database. Use a disposable local database for evaluation unless you have reviewed the migration and deployment behavior.

## Run locally

Install a compatible .NET 10 SDK and SQL Server. Configure the settings above, then from the repository root:

```bash
dotnet restore AutoSysAdmin.slnx
dotnet run --project AutoSysAdmin.Web/AutoSysAdmin.Web.csproj
```

These commands were not run during this review. A security review is required before any deployment beyond a trusted local development environment.

## Solution layout

```text
AutoSysAdmin.slnx
AutoSysAdmin.Core/
AutoSysAdmin.Application/
AutoSysAdmin.Infrastructure/
AutoSysAdmin.Web/
```

## License

`LICENSE.txt` contains MIT license text, but its copyright year and holder remain placeholders. Complete and verify those fields before relying on it for distribution.
