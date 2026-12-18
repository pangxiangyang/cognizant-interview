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

## 18 Dec 2026: build step 1, claim rules

### 7. Claim workflow and liability calculation
- **Asked:** Start building, stopping after the claim rules so I can check them.
- **AI built:** The claim workflow and liability calculation, with 49 tests. 47 were written first and seen failing; the two for required market and currency were added after the code.
- **Rules the AI chose without asking me:**
  - A reserve must be set before a claim can be approved.
  - Only the officer who picked up a claim can act on it. There is no reassignment yet.
  - The same officer can approve and settle a claim.
  - The approved amount may be higher than the reserve.
- **My review:**
  - Same officer approving and settling: kept. No need to overcomplicate the workflow now. A second approver is a possible next step.
  - Approving more than the reserve: changed. It is now blocked, and the officer has to raise the reserve first. The AI had flagged this and recommended blocking it.
  - The other two rules were listed for me, and I did not comment on them.

### 8. Database
- **AI offered:** SQL Server (needs installing) or SQLite (no install). It recommended SQL Server.
- **Outcome:** SQL Server. I will install it.

## 18 Dec 2026: build step 2, database, API and outbox

### 9. SQL Server Express or Developer?
- **Asked:** What's the difference between the two?
- **AI recommended:** Developer, as it is closer to production. It said Express would also work.
- **Outcome:** I chose Express. I don't want to keep a bigger SQL Server on my PC for no reason.

### 10. Database, API, login, outbox and notifications
- **AI built:** Everything in the backend plan, with tests that run against the real SQL Server.
- **Changed from the plan by the AI:** The workload and liability dashboards read live claims instead of being updated by events. With one database that is simpler and never out of date. Only notifications use the outbox.
- **Choices the AI made without asking me:**
  - A claim is overdue when still with the team more than 7 days after submission, but not while waiting on the claimant.
  - A claimant can only claim on their own policy, and the policy sets the market and currency.
  - Claimants never see the reserve.
  - If two officers grab the same claim, the second one is refused.
  - A failed event is retried 10 times, then left in the table with its error.
- **Problems found on the way:**
  - A package pulled in by others had a known security hole. Pinned a fixed version.
  - The first run of the outbox tests failed for the wrong reason (missing tables), so the AI fixed that and reran them before writing the code.
  - A new test used a made-up officer and broke the workload test. Fixed the test.
- **Outcome:** Waiting for my review.
