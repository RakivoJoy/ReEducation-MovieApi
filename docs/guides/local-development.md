# Local development and verification

## Reinstall on Windows x64

The project targets .NET 10. Use current servicing updates within that major version. The versions below describe the working setup on 16 December 2026. Only the repository tools are pinned to these exact versions.

| Component | Verified version |
| --- | --- |
| WinGet and Git for Windows | 1.30.320 and 2.56.1.windows.2 |
| .NET SDK and ASP.NET Core runtime | 10.0.405 and 10.0.16 |
| SQL Server 2025 Standard Developer and ODBC sqlcmd | 17.0.1000.7 |
| VS Code | 1.150.0 |
| C# Dev Kit, C# and .NET Install Tool | 11.12.10, 11.10.7 and 3.2.0 |
| SQL Server (mssql) extension | 1.48.1 |
| Local tools from `.config/dotnet-tools.json` | dotnet-ef 10.0.15 and DocFX 2.78.5 |

### 1. Install the development tools

Run the commands for missing components in PowerShell. Approve Windows administrator prompts. For SQL Server, use the default instance (`MSSQLSERVER`) with Windows Authentication and give your development account access. Developer edition is for development and testing only.

```powershell
winget install --id Git.Git --exact
winget install --id Microsoft.VisualStudioCode --exact
winget install --id Microsoft.DotNet.SDK.10 --exact
winget install --id Microsoft.SQLServer.2025.Developer --exact
```

If WinGet fails to elevate the SDK installer, run the [Microsoft .NET 10 SDK installer](https://dotnet.microsoft.com/download/dotnet/10.0) as administrator. The SDK includes the runtime.

Restart VS Code and open a fresh PowerShell terminal. These editor extensions are optional for command-line builds. C# Dev Kit installs its C# and .NET tooling dependencies.

```powershell
code --install-extension ms-dotnettools.csdevkit
code --install-extension ms-mssql.mssql
dotnet --list-sdks
Get-Service MSSQLSERVER
```

Expect a 10.0 SDK and a running SQL Server service.

### 2. Restore the repository

For a fresh clone, run these commands from your preferred parent folder. For an existing clone, open its root instead.

```powershell
git clone https://github.com/RakivoJoy/ReEducation-MovieApi.git
Set-Location ReEducation-MovieApi
```

On a fresh clone, enable the repository commit hook with `git config --local core.hooksPath scripts/git-hooks`. Preserve any existing custom hooks when reusing a clone.

Run `dotnet nuget list source`. If nuget.org is missing, run `dotnet nuget add source https://api.nuget.org/v3/index.json --name nuget.org`. If it is disabled, run `dotnet nuget enable source nuget.org`.

```powershell
dotnet tool restore
dotnet restore MovieApi.slnx
dotnet dev-certs https --trust
```

### 3. Connect and verify

In VS Code, run **MS SQL: Add Connection**. Use `lpc:localhost`, Windows Authentication and **Trust Server Certificate** for this local instance. After creating the databases below, refresh **Connections > Databases**. The schema lives in `src/MovieApi.Data/Migrations`. There is no SQL database project to open.

If PowerShell cannot find `sqlcmd`, add the bundled ODBC tools to the current terminal session before continuing.

```powershell
$env:Path += ';C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\180\Tools\Binn'
sqlcmd -S lpc:localhost -E -C -b -Q "SELECT @@VERSION"
```

Continue through **SQL Server**, **Run the application** and **Run verification** below. Expect both databases to report `ONLINE`, migrations to complete and zero failed tests. Check dependency warnings with `dotnet package list MovieApi.slnx --vulnerable --include-transitive`.

## SQL Server

The Windows Development configuration uses Windows Authentication, the local default SQL Server instance, and the `MovieApiDev` database. The development connection trusts the local server certificate. From the repository root, create the local databases and apply the EF Core migrations.

```powershell
sqlcmd -S lpc:localhost -E -C -b -i scripts/sql/create-movieapi-databases.sql
dotnet tool restore
dotnet ef database update --project src/MovieApi.Data --startup-project src/MovieApi -- --environment Development
```

Set `ConnectionStrings__MovieApi` to use another database or server. Keep credentials in environment variables or another secret store.

If you apply migrations using `sqlcmd`, generate an idempotent script from the current EF Core migrations before running it against the target database.

```powershell
dotnet ef migrations script --idempotent --project src/MovieApi.Data --startup-project src/MovieApi --output scripts/sql/movieapi-schema.sql -- --environment Development
```

## Run the application

```powershell
dotnet run --project src/MovieApi --launch-profile https
```

The `http` and `https` profiles apply pending migrations and populate an empty catalog with demo data. Startup preserves existing catalog entries. Set `SeedData__Enabled` to `false` on your local profile to skip startup initialization.

The public Blazor catalog is at `/movies`. The [Blazor walkthrough](blazor-walkthrough.md) covers the pages and forms. For editor sign-in, follow the [Entra configuration guide](blazor-entra.md).

## Run verification

```powershell
dotnet test MovieApi.slnx -c Release
# Or restore, build, and test with the verification script.
pwsh -File scripts/verify.ps1
```

On Windows, the integration tests default to the local SQL Server instance. They create and remove databases named `MovieApiIntegrationTests_<id>`. Set `MOVIEAPI_TEST_SQLSERVER` to a connection string with database creation and removal permissions when targeting another development or test instance. GitHub Actions uses a disposable SQL Server container.

GitHub shows separate **Build** and **xUnit tests** checks. Pull requests build automatically. Add the `run-tests` label to run the full xUnit suite on that PR and its later commits while the label is attached. For a manual run, open **Actions → Verify → Run workflow** and select the branch. CI treats build warnings as errors.

The Verify workflow checks `main` nightly at 03:17 Stockholm time. It runs the suite if the current commit lacks a successful nightly or manual test run on `main`. A failure is retried the next night if the same commit is still current.
