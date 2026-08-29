# Keneesty

The solution starts with the platform authentication authority. IdentityServer issues OAuth 2.0/OpenID Connect tokens; Keneesty services remain responsible for dynamic roles, permissions, request assignments, scoped access, and audit decisions.

## IdentityServer

Prerequisites: .NET 9 SDK and SQL Server LocalDB (or override `ConnectionStrings__IdentityDatabase`).

Set the initial administrator only through local user-secrets or environment variables:

```powershell
cd src/Keneesty.IdentityServer
dotnet user-secrets set "BootstrapAdmin:Email" "admin@example.org"
dotnet user-secrets set "BootstrapAdmin:Password" "replace-with-a-long-random-password"
dotnet run
```

The administration portal is an ASP.NET Core MVC application hosted by IdentityServer. With IIS Express, open `https://localhost:44367/`; anonymous users are redirected to `/account/login`, and authenticated Super Admin users continue to `/portal`.

Never commit bootstrap passwords, database credentials, signing keys, or Duende license keys. Production must use managed secrets, persisted data-protection keys, a durable signing-key strategy, and a valid Duende license.

## Microservices solution

Open `Keneesty.sln`. The solution contains the IdentityServer, API gateway, shared building blocks/contracts, and six independently deployable platform services. Service ownership and data-boundary decisions are documented in `docs/microservices-architecture.md`.

Build and test everything:

```powershell
dotnet restore Keneesty.sln
dotnet build Keneesty.sln --no-restore
dotnet test Keneesty.sln --no-build
```

Run the local container topology after setting secrets in the current shell:

```powershell
$env:KENEESTY_SQL_PASSWORD = "use-a-long-random-development-password"
$env:KENEESTY_ADMIN_EMAIL = "admin@example.org"
$env:KENEESTY_ADMIN_PASSWORD = "use-another-long-random-development-password"
docker compose up --build
```

The gateway listens on `http://localhost:5000` and IdentityServer on `http://localhost:5001`. Every API exposes `/health`. Docker Compose is a development topology; production requires TLS termination, managed secrets, durable key storage, database high availability, and independent service deployment policies.
