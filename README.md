# XpEventApi

DevFest event API: events, quests, deliverable submissions, XP, media uploads and notifications.
ASP.NET Core (.NET 10), PostgreSQL, Redis, local-disk or S3-compatible media storage.

## Architecture (n-tier)

```
DevFest.Api              Controllers, Filters, Middleware, Workers, Extensions (DI), Program.cs
   └─ DevFest.Application    Interfaces/I*Service  ·  Services/*Service  ·  Mappings  ·  Common  ·  Configuration
        ├─ DevFest.Infrastructure   Data (DbContext, migrations)  ·  Entities  ·  Interfaces/I*Repository  ·  Repositories  ·  Security
        ├─ DevFest.Redis            Client  ·  Configuration  ·  Interfaces  ·  Models  ·  Store (rate limit, refresh tokens, reminder ledger)
        ├─ DevFest.Storage          Client (Local + S3)  ·  Configuration  ·  Interfaces  ·  Models
        └─ DevFest.Firebase         Client (push sender)  ·  Interfaces  ·  Models  ·  Queue
DevFest.Domain           Dto  ·  Enums  ·  Exceptions   (referenced by every tier)
```

A controller calls a service, a service calls repositories and the Redis / Storage / Firebase clients.
Business rules live in the services; entities are plain classes. Expected business failures are `DomainError`
exceptions, turned into HTTP codes by `DomainExceptionFilter`.

Background work (`DevFest.Api/Workers`): `PushWorker` drains the push queue, `ReminderWorker` sends scheduled
announcements and deadline reminders. Both can be turned off with `Workers__Enabled=false`.

## Run locally

```bash
cp .env.example .env          # replace every REPLACE_ME value
docker compose up -d          # PostgreSQL, Redis  (add `--profile s3` for SeaweedFS)
dotnet run --project DevFest.Api
```

API docs (Development only): `/scalar`. Health check: `/health`.
Migrations are applied at startup; an organizer account is created from the `Seed__*` variables.

New migration:

```bash
dotnet ef migrations add <Name> -p DevFest.Infrastructure -s DevFest.Api -o Migrations
```
