# AutoSysAdmin

An ASP.NET Core MVC project for experimenting with system-administration tools. The current solution is organized into Core, Application, Infrastructure, and Web projects.

## Features represented in the source

- File browsing and file operations within a configured storage root.
- Password-based file encryption and decryption operations.
- Log analysis using a supplied regular-expression pattern.
- Operation logging. The scheduler service is a stub.
- Entity Framework Core persistence and Hangfire SQL Server integration.

AutoSysAdmin is a single-user local demo. Run it on a trusted machine with disposable files. Keep it off shared servers, reverse proxies, and public networks.

## Technology

- C# and ASP.NET Core 10 MVC
- Entity Framework Core and SQL Server
- Hangfire with SQL Server storage

## Configuration

The web project reads database settings named `DefaultConnection` and `HangfireConnection`, and file storage configuration under `FileStorage:RootPath`. Supply local values through user secrets or an untracked local settings file. Never commit passwords, connection strings, or encryption passwords.

Managed files live under `AutoSysAdmin.Web/App_Data/managed-files` by default. Set `FileStorage:RootPath` to a dedicated directory outside the web root if needed. Keep it writable only by your trusted local account. Symbolic links and Windows reparse points are rejected during file operations.

If you used an older checkout, stop the app and move any files you want to keep out of `AutoSysAdmin.Web/wwwroot/uploads` into the new managed directory before restarting. Files left under the old web-root directory can still be served locally as static content.

At startup, the web project applies EF Core migrations to the configured application database. Use a disposable local database for evaluation unless you have reviewed the migration and deployment behavior.

## Run locally

Install a compatible .NET 10 SDK and SQL Server. Configure the settings above, then from the repository root:

```bash
dotnet restore AutoSysAdmin.slnx
dotnet run --project AutoSysAdmin.Web/AutoSysAdmin.Web.csproj
```

Open the localhost URL printed by the app. The demo accepts requests from loopback addresses and assumes a single trusted local operator.

## Encrypted files

New `.enc` files use the `ASA2` format. AutoSysAdmin authenticates the header and ciphertext before decrypting, and replaces the destination only after writing and validating the complete output. Use a long, unique passphrase and keep a separate copy of important files.

To open an older `ASAE` file you created and still trust, select **Read a trusted legacy file** in **Decrypt File**. Legacy files lack an integrity check. Keep the original encrypted file until you have checked the decrypted contents and can re-encrypt them in the new format.

## Solution layout

```text
AutoSysAdmin.slnx
AutoSysAdmin.Core/
AutoSysAdmin.Application/
AutoSysAdmin.Infrastructure/
AutoSysAdmin.Web/
```

## License

The original project code is available under the [MIT License](LICENSE.txt). Bundled frontend libraries retain their own license notices under [`AutoSysAdmin.Web/wwwroot/lib/`](AutoSysAdmin.Web/wwwroot/lib/).
