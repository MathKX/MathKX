# Infrastructure

`main.bicep` describes what MathKX runs on in Azure, in Norway East ([ADR 0009](../docs/architecture/decisions/0009-host-on-azure-app-service.md); [specs/007 research R15](../specs/007-profiles-and-persistence/research.md#r15-infrastructure-as-code)). Nothing deploys it automatically. Deploying it is the owner's step, because it creates resources that cost money.

## What it does

- **The database**, one of two ways, chosen with `databaseHost`:
  - **An existing PostgreSQL server**: MathKX gets its own database and user there. The template creates no server and no network, and does not change the server.
  - **A new server** (`databaseHost = ''`): the smallest tier, in a private network that only the web app reaches. It costs money every month. That it is private cannot be changed later.
- **Key Vault** holds the database connection and the mail provider's key.
- **The web app** gets its settings. `profilesEnabled` decides whether they include the database; without it, the service runs in guest mode. The mail provider is optional: without it, profiles have no email.
- **Logs** are kept 30 days.

The template owns all the web app's settings: one that is added in the portal and not here is removed at the next deployment. It does not manage the App Service plan, the custom domain and its certificate, or the identity that GitHub deploys with.

## An installation's values

Copy `example.bicepparam` to `production.local.bicepparam` and fill it in. Git ignores `*.local.bicepparam`. The two secrets are never in the file; it reads them from the environment.

The commands need PowerShell 7 (`pwsh`), not the Windows PowerShell that Windows comes with. If `az account show` names another subscription than the web app's, add `--subscription '<name>'` to each `az` command.

Make the database password, and type the mail provider's key, or press Enter if there is none yet. Keep the window open until you have deployed:

```powershell
$env:MATHKX_DATABASE_PASSWORD = -join (1..40 | ForEach-Object { 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789'[[Security.Cryptography.RandomNumberGenerator]::GetInt32(62)] }); $env:MATHKX_MAIL_KEY = Read-Host 'Mail key' -MaskInput
```

## With an existing server

The server must keep the promises in the privacy notice: it is in Norway East, keeps its backups 7 days, and has no geo-redundant backup. PostgreSQL 17 and 18 are tested. Its firewall must let the web app in.

Make the database and its user, once, as the server's administrator. Docker works like Podman here:

```powershell
podman run --rm -it -v "${PWD}/infra:/infra:ro" docker.io/library/postgres:18 psql "host=<server>.postgres.database.azure.com user=<administrator> dbname=postgres sslmode=require" -v password=$env:MATHKX_DATABASE_PASSWORD -f /infra/existing-server.sql
```

The user owns the database `mathkx` and has no rights to the other databases' tables. The server's other users cannot connect to `mathkx`, but its administrator can.

## With a new server

Azure closes some regions to new PostgreSQL servers, subscription by subscription. This lists the sizes the subscription can create; an empty list means that the region is closed, and opening it takes a support request of the type "Service and subscription limits":

```powershell
az postgres flexible-server list-skus --location norwayeast --output table
```

```powershell
az provider register --namespace Microsoft.DBforPostgreSQL
```

## Deploying

The one who deploys must be able to create role assignments in the resource group (Owner, or User Access Administrator as well as Contributor). Key Vault must be registered, once for each subscription:

```powershell
az provider register --namespace Microsoft.KeyVault
```

See what would change. It changes nothing itself:

```powershell
az deployment group what-if -g '<the web app''s resource group>' -p infra/production.local.bicepparam
```

Check that a PostgreSQL server is in the list only if you want a new one. Then deploy, with `profilesEnabled` false. The web app restarts:

```powershell
az deployment group create -g '<the web app''s resource group>' -p infra/production.local.bicepparam
```

`/api/session` must still say `"profiles":"unavailable"`.

Turn profiles on only after the checks in [tasks T102 and T103](../specs/007-profiles-and-persistence/tasks.md): set `profilesEnabled` to true, and deploy again. The secrets are in the vault now, so the environment variables can be empty. The service migrates the database before it answers. If it does not start, deploy with `profilesEnabled` false: that takes it back to guest mode and keeps the database.

`/api/session` then says `"profiles":"available"`, and `"emailOffered"` says whether profiles have email.

Azure does not keep what the service writes when it fails to start. To see why, turn the log on while profiles are on, restart the web app, wait a minute, and download the log; the error is in `LogFiles/*_default_docker.log`. The next deployment turns the log off again:

```powershell
az webapp log config -g '<the web app''s resource group>' -n '<the web app>' --docker-container-logging filesystem; az webapp restart -g '<the web app''s resource group>' -n '<the web app>'
```

```powershell
az webapp log download -g '<the web app''s resource group>' -n '<the web app>' --log-file startup-log.zip
```

## Later

- **Adding email**: put the mail provider's key in the environment, set its project and address, and deploy. `/api/session` must then say `"emailOffered":true`. Do not take email away again: the learners who have added an address would lose that way back in, and could not see or remove the address.
- **A new password or mail key**: deploy with the new value in the environment, and restart the web app. It otherwise reads a changed secret only within a day. With an existing server, change the password there too.
- **What-if shows more than will change**: it lists `plan` and `schema` of the log tables as deleted, and some of the web app's settings as created, because the template does not repeat what Azure fills in.
