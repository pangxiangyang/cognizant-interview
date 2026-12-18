# Claims Platform

A motor claims platform for claimants and claims staff. Claimants report an incident, track it and answer questions. Officers pick up claims, assess them and take them to settlement or rejection, with a view of team workload and outstanding liability.

**Status:** one complete motor claim flow works end to end, from the Angular app to SQL Server.

## Run it

You need the .NET 10 SDK, Node.js 24, and SQL Server Express on `localhost\SQLEXPRESS`, with your Windows login able to create databases.

Start the API in one terminal:

```powershell
dotnet run --project backend/src/Claims.Api
```

Then the web app in a second one:

```powershell
npm --prefix frontend install
```

```powershell
npm --prefix frontend start
```

It opens http://localhost:4200. Each browser tab has its own login, so you can have a claimant and an officer open side by side.

The first run creates the `ClaimsPlatform` database and fills it with demo data. The API listens on http://localhost:5214, with its OpenAPI spec at `/openapi/v1.json`.

To try the API on its own, import [docs/claims-platform.postman_collection.json](docs/claims-platform.postman_collection.json) into Postman and run the folders in order.

| User | Role | Password |
|---|---|---|
| `mei` | Claimant (Singapore policy) | `Demo123!` |
| `arjun` | Claimant (Thailand policy) | `Demo123!` |
| `olivia`, `daniel` | Officer | `Demo123!` |

These are fake accounts, created only when the app runs in Development.

## Test it

```powershell
dotnet test backend
```

```powershell
npm --prefix frontend test -- --watch=false
```

The API tests use the same SQL Server. They delete and recreate their own database, `ClaimsPlatform_Tests`, on every run.

## How a claim moves

```mermaid
stateDiagram-v2
    [*] --> Submitted
    Submitted --> UnderReview: officer picks up
    UnderReview --> InfoRequested: officer asks
    InfoRequested --> UnderReview: claimant answers
    UnderReview --> Approved: needs a reserve
    UnderReview --> Rejected: needs a reason
    Approved --> Settled: paid
```

The rules live in [Claim.cs](backend/src/Claims.Domain/Claim.cs).

## Main decisions

**One service, split into modules.** There is one team and one release cycle, so separate services would add cost without a benefit. Claims, notifications and login each have their own folder and database schema. Notifications would be the first to split out: it only learns about claims through events.

**REST for actions, events for side effects.** An officer approving a claim needs an answer straight away. Telling the claimant can happen a moment later.

**An outbox, not Kafka.** Each status change saves the claim and an event in one transaction, so an event can't get lost. A background worker then delivers it. Running a broker was overkill for this time limit. Adding one means a new `IEventPublisher` that writes to Kafka, plus a consumer that calls the existing handlers. Events can arrive twice, so the notification handler ignores repeats.

**Liability counts each open claim once**, at the best figure known: the approved amount, then the officer's reserve, then the claimant's own estimate, which is shown separately as "unassessed". Markets and currencies are never added together.

**Two officers can't take the same claim.** SQL Server's row version catches the clash and the second officer is told to reload.

**Claimants never see the reserve.** They get their own endpoints and response type, so internal figures can't leak through a shared one.

**One Angular app, two areas.** Claimants and officers log in on the same page and are sent to their own area. Each area is a separate download, so claimants never load the staff screens. The route guards are only for convenience: the API checks the role on every request.

**The backend owns the contract.** It publishes an OpenAPI spec, and the Angular client in `frontend/src/app/api` is generated from it. If the API changes in a way the frontend can't handle, the frontend stops compiling. To update it, start the API and run:

```powershell
curl.exe -o frontend/openapi.json http://localhost:5214/openapi/v1.json
```

```powershell
npm --prefix frontend run api
```

**The screens check for changes every 5 seconds**, because the other side can change a claim at any time. Polling is simple and fine at this size. SignalR would be the next step.

## Assumptions

- A claim is overdue when it is still with the team more than 7 days after submission. It isn't flagged while it is waiting on the claimant. The limit is set in `appsettings.json`.
- A policy decides the market and currency of its claims.
- The demo data uses Singapore and Thailand as examples. The brief doesn't name the six markets.

## Known limits

- The dashboards read live claims and calculate in memory. That is fine at this size, but would need SQL queries or a read model at real volume.
- An event that fails 10 times stays in the outbox table with its error. Nothing alerts anyone yet.
- The same officer can approve and settle a claim. A second approver would be a sensible next control.
- There is no file upload, claim reassignment, or check that the policy was active on the incident date.
- The login token is kept in the browser's session storage, and there is no lockout after repeated wrong passwords. A real deployment would use the company's identity provider.
- "Settled" records that a claim was paid. No payment system is connected.
