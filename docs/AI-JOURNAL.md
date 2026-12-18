# AI working journal

Tool: Claude Code (Opus 5.5). Claude drafts these entries from our actual chat as the work happens.
It covers design and build decisions. Where I accepted something without giving a reason, the entry says so.

## 18 Dec 2026: design, before any code

### 1. Which stack?
- **Asked:** The email lists Node.js and SQL Server, but the brief says C#/Java and leaves the database open. Is that an error?
- **AI said:** Not a conflict. Node is needed for Angular tooling, and SQL Server is allowed but not required. Suggested .NET + Angular + SQL Server.
- **Outcome:** Accepted.

### 2. Do we need Kafka?
- **AI proposed:** Kafka for "claim status changed" events, REST for everything else.
- **I challenged it:** First asked why we need it at all, then said it was overkill for a 5-hour build.
- **AI said:** Agreed, and changed its recommendation.
- **Outcome:** Overrode the original proposal. We use an outbox with in-process handlers, and Kafka is documented as the next step.
- **Trade-off:** We can't demo a running broker.

### 3. One service or microservices?
- **I challenged it:** Asked whether it should ideally be microservices, and then whether microservices + Kafka is always the best design without a time limit.
- **AI said:** No to both. Splitting pays off with several teams, different scaling needs or isolation needs. With more time it would add Kafka first, then split out notifications.
- **Outcome:** Accepted one service split into modules.

### 4. Does the design answer the brief's questions?
- **Asked:** Checked the proposal against the brief's list of eight questions.
- **AI said:** No. Entities, the API contract, the officer's view and liability exposure were not covered, and it proposed an answer for each.
- **Outcome:** Accepted the proposals without changes, apart from the open liability question below.

### 5. What does an unassessed claim count as in liability exposure?
- **Asked:** What liability exposure means in the first place.
- **AI offered:** (1) the claimant's estimate, marked unassessed, (2) zero until a reserve is set, (3) a fixed default. It recommended 1.
- **Outcome:** I chose 1. No reason recorded yet.

### 6. Scope
- **AI proposed:** Motor claims only, one complete flow, seeded test users with claimant and officer roles.
- **Outcome:** Accepted without changes.
