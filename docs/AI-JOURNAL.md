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
- **Outcome:** I chose 1. No reason recorded at the time.
- **My reason (added 22 Dec):** The claimant's estimate is the most they have asked for, so before assessment it is the safest figure for what the insurer may have to pay. Once an officer sets a reserve, that replaces it.
- **How that was worded:** I first called it the maximum liability borne by the insurer. The AI pointed out that an estimate isn't a hard limit, as repairs can cost more, and suggested this wording. I accepted it.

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
- **Outcome:** I chose Express, as I don't want to keep a SQL Server on my PC for no reason.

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
- **My review (21 Dec):** Kept the overdue rule and the dashboards reading live claims. I gave no reasons, and did not comment on the other choices.
- **My reasons (added 22 Dec):**
  - 7 days makes sure claims are processed on time and the queue is always manageable.
  - Reading live claims is for the demo. With a huge number of claims it would need caching and further work.

## 18 Dec 2026: build step 3, Angular app

### 11. Frontend
- **Asked:** Start the Angular app. The AI had listed what it would add: Angular's standard packages and a tool that generates the API client.
- **AI built:** Login, claimant pages (list, report an incident, track and answer) and staff pages (queue, my claims, claim actions, team dashboard).
- **Choices the AI made without asking me:**
  - The screens poll every 5 seconds instead of using SignalR.
  - The login is kept per browser tab, so a claimant and an officer can be open side by side.
  - The visual style: road-sign green, amber only when someone has to act, and a claim's progress drawn as a road.
- **Changed in the API along the way:**
  - Numbers must be real JSON numbers. The spec said "number or string", which made the generated client awkward.
  - Staff claims now say whether the claim is assigned to the person looking.
- **How it was checked:** 20 frontend tests, written together with the code and not before it. The AI also took a claim from submission to payment in a real browser, with a claimant and an officer logged in.
- **Found and fixed in the browser:** updates didn't say which claim they were about, long descriptions had nowhere to be read in full, and the phone header wrapped badly.
- **My review (21 Dec):** Kept the 5-second polling and the visual style. I gave no reasons, and did not comment on the other choices.
- **My reasons (added 22 Dec):**
  - SignalR would complicate the architecture unnecessarily. The dashboard has no high demand for real-time data.
  - The visual style is simple and serves its purpose, so it needs no further refinement.

## 21 Dec 2026: changes after trying the app

### 12. Claim ID for claimants and officers
- **Asked:** Show a claim ID in the claim list, and the matching ID on each update.
- **AI built:** Both, using the first 8 characters of the existing ID. Links and API calls still use the full one.
- **I then asked for more:** Make each update link to its claim, and show the ID to officers too.
- **AI built:** The whole update is now one link, with the claim ID underlined. The update text already was a link, but that wasn't clear. Officers see the ID in both lists and on the claim page. The AI also added it to the claimant's claim page.
- **Trade-off:** Two claims could in theory share a short ID. A proper claim number would need a database change.

## 22 Dec 2026: closing gaps from feedback

### 13. Feedback on the submission
- **Asked:** Pasted the feedback I got, without further instructions.
- **AI found:** The zip that looked like the submission held only the README, this journal and the Postman collection, so the code and tests it asked for already existed but weren't in it.
- **AI built (Opus 5.6):** A data model, API list, error table and screenshots in the README, and a test that tries every action from every status. The test was written after the code and passed first time.
- **AI flagged:** The feedback asks to document pagination on the staff queue, but there is none. The README now says so.
- **Missing reasons in #5, #10 and #11:** The AI asked me for them instead of filling them in. I gave them the same day, and they are marked as added on 22 Dec.

### 14. Pagination on the staff queue
- **AI offered:** Leave it as a documented limit, or build it. It recommended leaving it.
- **Outcome:** Overrode the recommendation. I asked for it to be built.
- **AI built:** Pages of 20 that start after the last claim seen, with links to the next and first page. The tests were written first and seen failing.
- **Choices the AI made without asking me:**
  - The page size of 20, and a limit of 100 for API callers.
  - Pages follow a claim, not a page number, so a claim isn't skipped when a colleague picks one up in between.
  - Only the queue is paginated, not the other lists.
- **Trade-off:** Officers can go to the next page or back to the first, but can't jump to a given page.

### 15. Error responses in the API contract
- **AI flagged:** The OpenAPI spec left out the 400, 401 and 403 responses.
- **Outcome:** I asked for them to be added.
- **AI built:** Each endpoint now lists the errors it can return, with tests that check the spec.
- **Problem found on the way:** Sending text as an amount returned a 500 in Development instead of a 400. Fixed, with a test that failed first.
