# Claims Platform

A motor claims platform for claimants and claims staff. Claimants report an incident, track it and answer questions. Officers pick up claims, assess them and take them to settlement or rejection, with a view of team workload and outstanding liability.

**Status:** one complete motor claim flow works end to end, from the Angular app to SQL Server.

**Contents:** [Screenshots](#screenshots) · [Run it](#run-it) · [Test it](#test-it) · [How a claim moves](#how-a-claim-moves) · [Data model](#data-model) · [API](#api) · [Where to look in the code](#where-to-look-in-the-code) · [Main decisions](#main-decisions) · [Known limits](#known-limits) · [AI journal](docs/AI-JOURNAL.md)

## Screenshots

One claim, from report to payment.

| Claimant | Officer |
|---|---|
| **1. Reports an incident**<br>![Form for reporting an incident](docs/screenshots/1-claimant-report.png) | **2. Finds it in the queue**<br>![Queue of unassigned claims, one marked overdue](docs/screenshots/2-officer-queue.png) |
| **3. Answers the officer's question**<br>![Claim progress with a form to answer the question](docs/screenshots/3-claimant-answer.png) | **4. Sets a reserve and approves**<br>![Claim details with reserve, question, approve and reject forms](docs/screenshots/4-officer-decide.png) |
| **5. Is told at every step**<br>![Claim list with a list of updates](docs/screenshots/5-claimant-updates.png) | **6. Sees team workload and liability**<br>![Liability by market and workload by officer](docs/screenshots/6-officer-team.png) |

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

[ClaimLifecycleTests.cs](backend/tests/Claims.Domain.Tests/ClaimLifecycleTests.cs) tries every action from every status, so any move that isn't in this diagram is proven to be refused.

## Data model

```mermaid
erDiagram
    USER ||--o{ POLICY : holds
    POLICY ||--o{ CLAIM : "is claimed on"
    USER ||--o{ CLAIM : "submits (claimant)"
    USER |o--o{ CLAIM : "handles (officer)"
    CLAIM ||--|{ STATUS_CHANGE : "has timeline"
    CLAIM ||--o{ OUTBOX_MESSAGE : "raises event"
    CLAIM ||--o{ NOTIFICATION : "is about"
    USER ||--o{ NOTIFICATION : receives

    USER {
        guid Id PK
        string Username UK
        string Role "Claimant or Officer"
    }
    POLICY {
        string PolicyNumber PK
        guid HolderId
        string Market
        string Currency
    }
    CLAIM {
        guid Id PK
        string PolicyNumber FK
        guid ClaimantId
        guid AssignedOfficerId "null until picked up"
        string Status
        decimal EstimatedAmount
        decimal Reserve "null until assessed"
        decimal ApprovedAmount "null until approved"
        rowversion RowVersion "catches clashing edits"
    }
    STATUS_CHANGE {
        long Id PK
        guid ClaimId FK
        string From
        string To
        guid ChangedBy
        string Note
    }
    OUTBOX_MESSAGE {
        long Id PK
        guid ClaimId
        string Payload
        datetime ProcessedAt "null while waiting"
        int Attempts
    }
    NOTIFICATION {
        long Id PK
        guid EventId UK "stops duplicates"
        guid UserId
        guid ClaimId
        string Message
    }
```

Main columns only. Each module has its own schema: `auth`, `claims`, `outbox` and `notifications`. Links between modules are plain IDs with no foreign key, so a module can be split out later. The only foreign keys are the two marked FK, both inside `claims`.

## API

The full contract is in [frontend/openapi.json](frontend/openapi.json).

| Who | Endpoint | What it does |
|---|---|---|
| Anyone | `POST /api/auth/login` | Log in and get a token |
| Claimant | `GET /api/my/policies` | Own policies |
| | `GET /api/my/claims` | Own claims, newest first |
| | `POST /api/my/claims` | Report an incident |
| | `GET /api/my/claims/{id}` | One claim with its timeline |
| | `POST /api/my/claims/{id}/info` | Answer the officer's question |
| | `GET /api/my/notifications` | The latest 50 updates |
| Officer | `GET /api/staff/queue` | Unassigned claims, oldest first, in pages |
| | `GET /api/staff/claims` | Claims assigned to me, oldest first |
| | `GET /api/staff/claims/{id}` | One claim, including the reserve |
| | `POST /api/staff/claims/{id}/pick-up` | Take a claim from the queue |
| | `PUT /api/staff/claims/{id}/reserve` | Set or change the reserve |
| | `POST /api/staff/claims/{id}/request-info` | Ask the claimant a question |
| | `POST /api/staff/claims/{id}/approve` | Approve an amount |
| | `POST /api/staff/claims/{id}/reject` | Reject with a reason |
| | `POST /api/staff/claims/{id}/settle` | Mark as paid |
| | `GET /api/staff/workload` | Team workload |
| | `GET /api/staff/liability` | Outstanding liability by market |

### Errors

| Status | When | Body |
|---|---|---|
| 400 | A field is missing or out of range, or the request can't be read | Problem details, with messages per field in `errors` when a field is invalid |
| 401 | Not logged in, or wrong username or password | Empty |
| 403 | Logged in with the wrong role | Empty |
| 404 | No such claim, or it belongs to another claimant | Empty |
| 409 | Someone else changed the claim first | Problem details |
| 422 | A claim rule was broken | Problem details, with the reason in `detail` |

"Problem details" is the standard `application/problem+json` format. A broken rule looks like this, and the app shows `detail` to the user as it is:

```json
{
  "title": "That isn't allowed",
  "status": 422,
  "detail": "Estimated amount must be more than zero."
}
```

The OpenAPI spec lists these for every endpoint they apply to. Anything unexpected is a 500, with no internal details in the body.

### Pagination

The staff queue comes in pages of 20. `limit` changes the size, from 1 to 100.

```
GET /api/staff/queue?limit=20
→ { "claims": [ ... ], "next": "<claim id>" }

GET /api/staff/queue?limit=20&after=<claim id>
→ { "claims": [ ... ], "next": null }
```

Pass `next` as `after` to get the following page. It is `null` on the last one. Pages start after a claim instead of at a page number, so officers don't skip any when a colleague picks one up in between. Claims are ordered by submission time, then ID.

The other lists aren't paginated. Notifications stop at the latest 50.

## Where to look in the code

| Topic | Files |
|---|---|
| Claim rules, with no database or web code | [Claims.Domain](backend/src/Claims.Domain) |
| Tables and migrations | [ClaimsDbContext.cs](backend/src/Claims.Api/Data/ClaimsDbContext.cs), [Migrations](backend/src/Claims.Api/Data/Migrations) |
| Outbox | Events are saved in [ClaimsDbContext.cs](backend/src/Claims.Api/Data/ClaimsDbContext.cs). [OutboxWorker.cs](backend/src/Claims.Api/Outbox/OutboxWorker.cs) polls and [OutboxProcessor.cs](backend/src/Claims.Api/Outbox/OutboxProcessor.cs) delivers and retries |
| Workload dashboard | `GetWorkload` in [StaffEndpoints.cs](backend/src/Claims.Api/Claims/StaffEndpoints.cs) loads all claims, then [TeamWorkload.cs](backend/src/Claims.Domain/TeamWorkload.cs) calculates |
| Liability dashboard | `GetLiability` in [StaffEndpoints.cs](backend/src/Claims.Api/Claims/StaffEndpoints.cs) loads open claims, then [LiabilityExposure.cs](backend/src/Claims.Domain/LiabilityExposure.cs) calculates |
| Backend tests | [Domain rules](backend/tests/Claims.Domain.Tests), [API and outbox on a real SQL Server](backend/tests/Claims.Api.Tests) |
| Frontend tests | [core.spec.ts](frontend/src/app/core/core.spec.ts), [claim-progress.spec.ts](frontend/src/app/shared/claim-progress.spec.ts), [claim-id.pipe.spec.ts](frontend/src/app/shared/claim-id.pipe.spec.ts), [staff-list-page.spec.ts](frontend/src/app/staff/staff-list-page.spec.ts) |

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

**The screens check for changes every 5 seconds**, because the other side can change a claim at any time. Nobody here depends on real-time data, so SignalR would complicate the architecture for little gain.

## Assumptions

- A claim is overdue when it is still with the team more than 7 days after submission. This is to get claims processed on time and keep the queue manageable. It isn't flagged while it is waiting on the claimant. The limit is set in `appsettings.json`.
- A policy decides the market and currency of its claims.
- The demo data uses Singapore and Thailand as examples. The brief doesn't name the six markets.

## Known limits

- The dashboards read live claims and calculate in memory. That is fine at this size, but would need SQL queries or a read model at real volume.
- Only the staff queue is paginated. A claimant's claims and an officer's own claims come back in one response.
- An event that fails 10 times stays in the outbox table with its error. Nothing alerts anyone yet.
- The same officer can approve and settle a claim. A second approver would be a sensible next control.
- There is no file upload, claim reassignment, or check that the policy was active on the incident date.
- The login token is kept in the browser's session storage, and there is no lockout after repeated wrong passwords. A real deployment would use the company's identity provider.
- "Settled" records that a claim was paid. No payment system is connected.
