# Field Event Management

Events from external sources are received by an independent **Agent** (HMAC-signed, queued in SQLite), delivered to the
**API** (ASP.NET Core, EF Core, SQL Server), and shown live to dispatchers in the **Angular** app through SignalR.

## Prerequisites

- .NET 10 SDK
- Node.js `^22.22.3`, `^24.15` or `>=26` (required by Angular 22) and npm
- SQL Server LocalDB (`(localdb)\MSSQLLocalDB`)
- PowerShell 7 (`pwsh`) for the sample-event script (a bash alternative is given below)

## Structure

| Path | Purpose |
|---|---|
| `backend/FieldEvents.Domain` | Event, status state machine, roles, status/reassignment history, User |
| `backend/FieldEvents.Application` | Ingestion service, DTOs, interfaces (IEventQueries, IEventCommands, IAuthService, notifier) |
| `backend/FieldEvents.Infrastructure` | EF Core `DbContext`, migrations, queries/commands, auth, dev user seeding |
| `backend/FieldEvents.Api` | REST API, JWT auth, SignalR hub (`/hubs/notifications`) |
| `backend/FieldEvents.Domain.Tests` | State machine / assignment unit tests |
| `agent/FieldEvents.Agent` | Minimal API (`POST /api/events`) + background delivery with a SQLite queue |
| `agent/FieldEvents.Agent.Tests` | HMAC validator tests |
| `agent/scripts/Send-TestEvent.ps1` | Signs and sends a sample event to the Agent |
| `frontend` | Angular 22 app (login, dispatcher, technician, event details) |

## One-time setup

```powershell
dotnet dev-certs https --trust          # HTTPS development certificate (accept the prompt)
powershell -ExecutionPolicy Bypass -File scripts/setup-dev.ps1     # works in Windows PowerShell 5.1 and PowerShell 7
```

`scripts/setup-dev.ps1` starts LocalDB, generates random secrets (JWT signing key, Agent API key, HMAC secret for source
`monitoring`), stores them with `dotnet user-secrets` (never in source control), configures exactly four development users (created when the API starts),
and runs `dotnet tool restore` and `dotnet ef database update`. It prints the user names, the demo password and the HMAC
secret to pass to `Send-TestEvent.ps1`.

> **Development only:** all four users (`dispatcher1`, `dispatcher2`, `tech1`, `tech2`) get the well-known demo password
> `Demo123!`. Never use it outside a local development machine.

Then log in at http://localhost:4200 as `dispatcher1` / `Demo123!`.

Re-running the script replaces the secrets and the user list. Users already in the database keep their old password hash;
run `scripts/setup-dev.ps1 -ResetData` to delete all events, history and users so the demo users are recreated on the next
API start.

<details>
<summary>Manual alternative (instead of the script)</summary>

Generate random values, for example `[Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))`.

API:

```powershell
cd backend/FieldEvents.Api
dotnet user-secrets set "ConnectionStrings:FieldEvents" "Server=(localdb)\MSSQLLocalDB;Database=FieldEvents;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:SigningKey" "<random, at least 32 characters>"
dotnet user-secrets set "Agent:ApiKey"   "<random agent api key>"

dotnet user-secrets set "SeedUsers:0:Username" "dispatcher1"; dotnet user-secrets set "SeedUsers:0:DisplayName" "Dispatcher One"; dotnet user-secrets set "SeedUsers:0:Role" "Dispatcher"; dotnet user-secrets set "SeedUsers:0:Password" "<password>"
dotnet user-secrets set "SeedUsers:1:Username" "tech1";       dotnet user-secrets set "SeedUsers:1:DisplayName" "Technician One"; dotnet user-secrets set "SeedUsers:1:Role" "Technician"; dotnet user-secrets set "SeedUsers:1:Password" "<password>"
dotnet user-secrets set "SeedUsers:2:Username" "tech2";       dotnet user-secrets set "SeedUsers:2:DisplayName" "Technician Two"; dotnet user-secrets set "SeedUsers:2:Role" "Technician"; dotnet user-secrets set "SeedUsers:2:Password" "<password>"
dotnet user-secrets set "SeedUsers:3:Username" "dispatcher2"; dotnet user-secrets set "SeedUsers:3:DisplayName" "Dispatcher Two"; dotnet user-secrets set "SeedUsers:3:Role" "Dispatcher"; dotnet user-secrets set "SeedUsers:3:Password" "<password>"
```

Agent:

```powershell
cd agent/FieldEvents.Agent
dotnet user-secrets set "Backend:ApiKey"      "<the same value as the API's Agent:ApiKey>"
dotnet user-secrets set "Sources:monitoring"  "<random HMAC secret for source 'monitoring'>"
```

Add more sources the same way (`Sources:<sourceId>`). The source id is sent in the `X-Source-Id` header.

### Database

```powershell
cd backend
dotnet tool restore
dotnet ef database update -p FieldEvents.Infrastructure -s FieldEvents.Api
```

</details>

Tables: `Events`, `StatusChanges`, `Reassignments`, `Users` (plus `__EFMigrationsHistory`).
The development users are created (password hashes only) when the API starts in Development.

## Run

Three terminals, from the repository root:

```powershell
dotnet run --project backend/FieldEvents.Api   -lp https   # API    https://localhost:7175
dotnet run --project agent/FieldEvents.Agent   -lp https   # Agent  https://localhost:7180
cd frontend; npm install; npx ng serve --port 4200           # UI     http://localhost:4200
```

If a `PORT` environment variable is set, remove it first (`Remove-Item Env:PORT`), otherwise `ng serve` may not use port 4200
and the API's CORS policy (which allows only `localhost:4200`) will reject the app.

Log in with a development user and `Demo123!`: `dispatcher1` / `dispatcher2` land on `/dispatcher`;
`tech1` / `tech2` land on `/technician`.

## Send a sample event

With PowerShell 7:

```powershell
pwsh agent/scripts/Send-TestEvent.ps1 -Secret "<HMAC secret printed by setup-dev.ps1>"                      # new event
pwsh agent/scripts/Send-TestEvent.ps1 -Secret "<secret>" -ExternalId DUP-1                         # run twice to test duplicates
```

Without PowerShell 7 (bash with `openssl` and `curl`, e.g. Git Bash):

```bash
SECRET='<Sources:monitoring secret>'; EXT=DUP-1
BODY="{\"externalId\":\"$EXT\",\"title\":\"Pump pressure low\",\"location\":\"Plant 2\",\"occurredAt\":\"2026-01-15T08:30:00Z\"}"
TS=$(date +%s)
SIG=$(printf '%s.%s' "$TS" "$BODY" | openssl dgst -sha256 -hmac "$SECRET" -hex | sed 's/^.* //')
curl -k -i -X POST https://localhost:7180/api/events -H "Content-Type: application/json" \
  -H "X-Source-Id: monitoring" -H "X-Timestamp: $TS" -H "X-Signature: $SIG" --data-binary "$BODY"
```

The Agent answers `202 Accepted`. `backend/FieldEvents.Api/ingestion.http` has requests that go straight to the backend with the Agent key.

## Tests

```powershell
dotnet test FieldEventManagement.slnx
cd frontend; npx ng test --watch=false
```

## What is implemented

- **Agent:** HMAC-SHA256 source authentication (5-minute window, 64 KB limit), durable SQLite queue with unique `(Source, ExternalId)`,
  retry with exponential backoff (max 5 minutes), 400/422 marked Failed, state kept across restarts.
- **Backend ingestion:** `POST /api/ingestion/events` (`X-Agent-Key`), idempotent on `(Source, ExternalId)` (201 new / 200 duplicate).
- **Auth:** `POST /api/auth/login` (JWT, 60 minutes, Dispatcher/Technician), server-side role checks;
  technicians only see events assigned to them (404 otherwise).
- **Reads:** `GET /api/events/active` (dispatcher), `/api/events/assigned` (technician), `/api/events/{id}` (with status and reassignment history, `rowVersion`), `GET /api/technicians` (dispatcher).
- **Domain rules:** only a dispatcher can cancel; a technician can change the status only of events assigned to them (close only from InProgress/WaitingForInformation).
- **Assign:** `POST /api/events/{id}/assign` (dispatcher) with optimistic concurrency (`rowVersion`, 409 on conflict).
- **Real time:** SignalR `eventCreated` to dispatchers after commit (not for duplicates); `technicianPresenceChanged` is sent by the hub.
- **Assignment notification:** SignalR `eventAssigned` `{ id, title }` to the assigned technician after a successful assign; the technician view shows a toast and reloads.
- **UI:** login, dispatcher list with toast and reload (also after reconnect), technician list, event details with Assign.

**Stubs (return 501, roles enforced):** reassign, status update, priority, close, cancel, assignment request, comments,
dispatcher dashboard, push subscriptions. The Domain already supports assign, reassign, status changes and the close/cancel rules.
The UI shows these as disabled "Not implemented" buttons.

**Design only (not implemented):** Web Push notifications, offline synchronization, assignment/reassignment notifications.

## Known limitations

- No UI for technician presence (the hub still emits `technicianPresenceChanged`); presence is in memory (single API instance).
- `CreatedAt` stores the event's occurrence time (`occurredAt`); the server reception time is only in the `eventCreated` message.
- New events get priority `Medium`; the ingestion contract has no priority.
- Reassignment exists in the Domain (only from `Assigned`) but has no working endpoint.
- Names are shown, but the API returns IDs too; a deleted user shows as "Unknown user".
- Development only: the Agent accepts the untrusted dev certificate for loopback addresses, the token is kept in `sessionStorage`, no refresh tokens, no rate limiting, delivered queue rows are never purged.
- Not covered by automated tests: ingestion service, API controllers, SignalR, Angular components (checked manually / by scripts).

## Demo script (5–6 steps)

1. **Happy path:** open the UI as `dispatcher1`; send a sample event. A toast and the new row appear without a refresh.
2. **Duplicate:** send the same `-ExternalId` again: Agent returns 202, nothing new appears in the UI, one row in SQL Server.
3. **Assignment and technician view:** open the event, choose `Technician One`, click Assign. Status becomes Assigned, history shows the dispatcher.
   If `tech1` is logged in, a toast appears and the event shows up in their list without a refresh.
   Log in as `tech1` in another window: the event is listed; `tech2` gets "Event not found" for it.
4. **409 conflict:** open a New event as `dispatcher1` and `dispatcher2` in two windows; assign in one, then in the other: the second shows the conflict message.
5. **Backend down and recovery:** stop the API, send two events (Agent still answers 202, the UI shows "Reconnecting…"), start the API:
   the Agent delivers the queued events, the label returns to "Connected" and the list reloads with both events, once each.
