# Local demo accounts

Use Windows PowerShell from the repository root. The [account store](../ADR/ADR-06-Identity-Storage.md) is separate from the catalog model. Keep this disposable SQL Server database on your machine.

## Private inputs

Open `%LOCALAPPDATA%\MovieApi\Provisioning` in Explorer. Only the owner should have access. On another machine create the directory, disable inherited permissions and grant only your account full control **before** creating any files. Use a password manager to generate different long random passwords including upper and lower case, digits and punctuation.

- In `teachers.json`, use one JSON object with the keys `testuser` and `testmoderator` and corresponding password strings. Share only the intended demo credentials privately.
- In `admin.json`, use one JSON object with the single key `admin` and a private password. Never distribute this file.

## Provision

```powershell
$env:ConnectionStrings__MovieApi = 'Server=lpc:localhost;Database=MovieApiAuthDemo;Integrated Security=True;TrustServerCertificate=True'
dotnet run --project src/MovieApi --launch-profile https -- --Provision teachers
dotnet run --project src/MovieApi --launch-profile https -- --Provision admin
```

Each command applies account migrations and exits. Success returns exit code 0. Repeat runs check existing passwords and grants. Missing files, mismatches and invalid roles must stop setup. Resolve mismatches privately. Keep passwords out of command arguments, screenshots, logs and Git.

## Rotation and removal

Normal login reads SQL Server, so move the credentials into your password manager and remove local input files when setup is complete. For rotation use Identity's password reset process through a trusted administrator and revoke existing sessions. For disposable demos you can instead recreate the isolated demo database from scratch after confirming no data needs preserving and seed with fresh inputs. Editing a file alone cannot reset a password. Never reuse the demo credentials elsewhere.
