# CAMPUSYNC Website Deployment Roadmap

## Project snapshot

- **Application:** ASP.NET Core MVC room reservation app, with Razor views and static files in `wwwroot`.
- **Runtime:** .NET 10 (`Campusync.csproj`). The hosting plan must support .NET 10 or run the app as a self-contained/container deployment.
- **Database:** SQL Server through EF Core. Three code-first migrations currently exist under `Data/Migrations`.
- **Authentication:** Cookie authentication with a 30-minute sliding lifetime. The cookie is HTTP-only and uses `SameSite=Lax`.
- **Startup behavior:** `Program.cs` invokes `AppSeeder.SeedAsync`, which applies migrations and seeds sample categories, rooms, demo users, and reservations.
- **Current local setup:** LocalDB connection string and Development launch profiles. No deployment pipeline, container files, or hosting configuration are present.

## Recommended first hosting target

Use **Azure App Service (Linux or Windows) with Azure SQL Database** for the first public deployment. This is a direct fit for the app's ASP.NET Core and SQL Server stack. Keep the app and database in the same region, enforce HTTPS, and use managed identity for database access where the selected hosting configuration supports it. A comparable .NET-capable host with managed SQL Server is also viable; the preparation and release gates below still apply.

## Roadmap

### 1. Decide launch requirements

- Confirm the production domain and campus ownership of DNS and TLS.
- Confirm `InstitutionalEmailDomain`, operating hours, room inventory, reservation rules, data-retention expectations, and who will administer accounts.
- Choose an app/database region, availability target, expected traffic, and database backup/restore requirements.
- Decide whether public registration is appropriate and how the first real administrator account will be provisioned.

**Exit check:** A named owner approves the domain, operational rules, administrator process, and hosting budget.

### 2. Remove demo-only production behavior

This is the main launch blocker. `AppSeeder.SeedAsync` currently sets `admin@test.com` / `admin123` on every startup and inserts a demo student and sample reservations when that student is absent. Do not deploy this behavior to a live database.

- Separate schema migration from demo-data seeding.
- Make demo data opt-in for local development only.
- Provision the initial production administrator through a one-time, controlled process that reads credentials from a secret store and does not reset the password on later starts.
- Decide whether initial room/category records should be imported from approved campus data rather than demo fixtures.
- Keep all production credentials and connection details outside source control.

**Exit check:** Starting the production app cannot create or reset a known demo login or add demo reservations.

### 3. Prepare application configuration and operations

- Configure the production SQL connection with a secret store or managed identity; remove the LocalDB assumption from production configuration.
- Set `ASPNETCORE_ENVIRONMENT=Production`, the real institutional email domain, and approved operating hours.
- Persist ASP.NET Core Data Protection keys outside ephemeral app storage (for example, shared durable storage). This keeps authentication cookies valid across restarts and multiple instances.
- Set the authentication cookie's `SecurePolicy` to `Always` for HTTPS production traffic; retain HTTP-only and an appropriate SameSite policy.
- Confirm exception handling, health monitoring, structured logs, alerting, and log retention without recording passwords, cookies, or sensitive reservation details.
- Confirm uploaded/static content needs. Current repository structure shows static assets but no user upload directory.

**Exit check:** Production settings are supplied by the host, secrets are not committed, and operational owners can detect app/database failures.

### 4. Make database releases controlled

- Review the existing EF Core migrations and create a production backup/restore plan before the first schema change.
- Avoid having every web instance run `Database.MigrateAsync()` concurrently at startup. Apply reviewed migrations as a deployment step or controlled one-off job before shifting traffic.
- Test migrations against a production-like SQL Server database with representative data, including rollback/forward-recovery steps.
- Configure automated backups and verify a restore procedure, not just backup creation.

**Exit check:** A documented release can apply schema changes once, verify them, and recover from a failed release.

### 5. Publish and wire up the website

- Add a repeatable Release publish step (`dotnet publish -c Release`) and deploy the published output through the chosen host's supported deployment method.
- Add a deployment pipeline triggered from the main branch, with a staging slot/environment before production.
- Configure app settings and database access in the hosting platform, then add the custom domain and HTTPS certificate.
- Enable HTTPS-only routing and verify health checks, static assets, Razor routes, login/logout, role restrictions, room search, reservation requests, admin approval, and PDF slip downloads.

**Exit check:** Staging is reachable over HTTPS and the essential user and administrator flows work against a non-demo database.

### 6. Launch and maintain

- Load approved campus rooms/categories and create the initial administrator account through the controlled process.
- Confirm domain/DNS, certificate renewal, backup alerts, monitoring alerts, support ownership, and a rollback contact before opening registration.
- Start with a limited campus pilot, review logs and reservation data quality, then open access according to the agreed launch plan.
- For each release: review code and migration changes, back up the database, deploy to staging, validate flows, deploy to production, and monitor errors and database health.
- Schedule dependency/runtime updates and periodic access, backup-restore, and security reviews.

**Exit check:** Campus owner accepts the pilot and support team has a routine for incidents and updates.

## Release checklist

- [ ] Demo seed accounts and demo reservations disabled in production
- [ ] Initial administrator provisioned securely; no default password remains
- [ ] Production database configured and reachable using least-privilege credentials
- [ ] Migrations reviewed, applied through a controlled release step, and backed up
- [ ] Data Protection keys persisted across restarts/instances
- [ ] Production environment settings and campus rules confirmed
- [ ] HTTPS domain active; secure authentication cookie verified
- [ ] Logs, health monitoring, alerts, and backup restore process verified
- [ ] Registration, login, authorization, reservations, approvals, and PDF downloads smoke-checked in staging
- [ ] Campus owner approves launch and operational support

## Current scope and known gaps

The project README identifies email notifications, calendar integration, recurring reservations, exports, and a facility-coordinator role as outside the current build. These are not prerequisites for publishing the current feature set, but the campus should decide whether any are required before launch. The most urgent technical prerequisite is removing the unconditional demo administrator reset and separating production migrations from startup seeding.
