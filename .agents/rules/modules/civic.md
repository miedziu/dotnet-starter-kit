# Civic module

Owned module (`src/Modules/Civic/`). The product's domain: TERC territories, the 41 electoral
districts, candidate profiles, proposals and voting, unit chats, three-step
registration, referral points and candidate support. One FSH module organised into six
internal concerns — Location, User, Proposal, Candidate, Points, Chat (see
`docs/adr/0002-civic-one-module-six-concerns.md`); folders are grouped by concern under
`Domain/`, `Data/Configurations/`, `Features/v1/` and Contracts, over one DbContext/schema.

## Tenancy

The product is **single-tenant** (platform tenant `root`). Every Civic entity implements
`FSH.Framework.Core.Domain.IGlobalEntity`, so `BaseDbContext` skips tenant isolation: no `TenantId`
column, no tenant query filter. `GlobalEntityConventionTests` fails the build if a new entity in
`FSH.Modules.Civic` forgets the marker.

Do **not** model territories or electoral districts as tenants. They are domain aggregates, not
isolation boundaries.

## Two different "districts" — keep them straight

| Concept | Entity | Key | Meaning |
|---------|--------|-----|---------|
| Electoral district (okręg wyborczy) | `ElectoralDistrict` | `Guid` | One of the **41** constituencies. `Code = "PL-{n:D2}"`. |
| Powiat (TERC county) | `District` | `int` | `woj*100 + pow` (4 digits), e.g. `201`. |
| Voivodeship (TERC) | `Voivodeship` | `int` | 2-digit `woj`. |
| Commune (gmina, TERC) | `Commune` | `int` | `woj*100000 + pow*1000 + gmi*10 + rodz` (7 digits). |

`Candidate.ElectoralDistrictId` points at the 41-row `ElectoralDistricts` table. A TERC
`District` optionally maps to one electoral district via `District.ElectoralDistrictId` (populated
from `Data/Seed/powiaty_okregi.csv`), which is how a user's own electoral chat is derived at
registration. Electoral districts are for elections only — proposals are scoped to TERC
territories (Country/Voivodeship/District/Commune, City later), never to an electoral district.

## Data

- Schema: `civic` (`CivicDbContext.Schema`).
- Raw source table: `public.teryt_terc` (`woj, pow, gmi, rodz, nazwa`), created by the migration and
  populated from the committed CSV. The normalised tables can always be rebuilt from it.
- Seed files (copied next to the binary):
  - `Data/Seed/teryt_terc.csv` — UTF-8, semicolon, header
    `WOJ;POW;GMI;RODZ;NAZWA;NAZWA_DOD;STAN_NA`. Column 5 is the display name.
  - `Data/Seed/powiaty_okregi.csv` — `powiatCode;electoralDistrictNumber`.
- `CivicSeedData` seeds the 41 electoral districts, the Country row (Polska) and starter proposals
  (Country-scoped, Perpetual, Published, no author) idempotently, then runs `TercSeed.SeedAsync`.
  Missing CSVs log a warning and leave the tables empty instead of failing startup.
- `CivicDemoSeedData` is dev-only demo content, invoked solely by the DbMigrator `seed-demo` verb
  (never by `CivicDbInitializer`): 7 fictional candidates per electoral district (profiles in the
  reserved `1_000_001+` id block) and the 7-title starter proposal set in every scope (Country,
  each Voivodeship, powiat zielonogórski `809`, gmina Sulechów `809063`), plus a minimal activity
  layer (votes/sentiments/tags/referrals/approvals, ≥1 per seeded entity). Idempotent per entity;
  proposal dedup is by normalized (Title, ScopeLevel, ScopeId).
- Aggregates are `AggregateRoot<Guid>` / `BaseEntity<int>` + `ISoftDeletable` where applicable;
  indexes are filtered on `"IsDeleted" = FALSE`.
- Migration folder: `src/Host/FSH.Starter.Migrations.PostgreSQL/Civic/`, with five sequential
  concern initials — `InitialCivicLocation`, `InitialCivicUser`, `InitialCivicProposal`,
  `InitialCivicCandidate`, `InitialCivicPoints` (Chat has no tables). Replacing the old single
  `InitialCivic` was a fresh-baseline rewrite: recreated dev DBs apply all five.

## Registration, profile and points

Three steps, all in this module:

1. `POST /registration/step1` (anonymous) — creates the Identity account (generated username), opens
   a `CivicUserProfile` with an opaque `RegistrationToken` (24h), and returns a JWT + refresh token
   so the client is signed in immediately. Because the wizard has no mailbox round-trip between
   steps, step 1 also confirms the new account's email (`AdminConfirmEmailAsync`): Identity's token
   generation rejects unconfirmed users, so without this the immediate sign-in would 401.
2. `PUT /registration/step2` (JWT **+** `X-Registration-Token`) — validates and stores the TERC
   voivodeship/powiat/commune and resolves the electoral district from the powiat mapping.
3. `PUT /registration/step3` (JWT + `X-Registration-Token`) — stores the display handle and names,
   updates Identity's first/last name, and clears the token.

Step 1 accepts `referralUserNames` — handles accumulated by the portal from `/r/{username}` visits
in browser storage (newest ten kept, never cleared, no expiry, so a later registration in the same
browser inherits the same list; that identical referrer user set is the duplicate-account signal). Each
handle is resolved case-insensitively against **completed** profiles only; unknown or incomplete
handles are silently dropped. `CivicReferral` rows for the resolved referrer users are created at step 1, in the same save as the profile — a registration abandoned after step 1 therefore still credits its referrer users.

A "Registered user" is a profile with registration complete; voting on proposals/candidates,
posting chat, creating proposals and standing as a candidate all require it (the resolver's
required path checks `IsRegistrationComplete`). Step 1 also accepts a hidden `requiredName` field:
if filled, the new profile's reputation starts at -128 instead of 1.

Referral points: only **referrer users** earn, one level deep, **full current value per referral**. A
new referred user may have up to ten referrer users (`Referrals` is keyed by `(ReferrerUserIntId,
NewReferredUserIntId)`). Internal Civic references to users use the profile's PK, which is the Identity user's `IntId` (int, generated by the `identity.Users` sequence and copied at registration; see `docs/adr/0004-identity-intid-internal-key.md`) — real `Restrict` FKs point at `UserProfiles`, there is no cross-schema FK to Identity, and the profile stores no Guid/string Identity id at all. Guid→IntId resolution is server-only via `IUserIntIdResolver`; the Guid/string Identity id remains the external/public id (JWT subject, DTOs, routes) and IntId never appears in tokens, DTOs or routes, as do
`CandidateId`/`ProposalId` on vote rows. The value starts at 10; users vote 10–20 (`ReferralPointVote`); after **more than 10** votes the value becomes the rounded average, clamped to 10–20. Points are **not** stored: balances and CandidateVote weights are derived as **5 Base points (granted on completion) + `referrals × currentValue`**. A user has at most one `CandidateVote` **per election** (`(ElectionId, UserIntId)` key, owned by the Candidate concern); casting moves it, withdrawing deletes it, and the whole balance is committed at once while the target candidate is counted.

Address changes (`PUT /profile/territory`, Registered users only): district-changing moves are counted forever in a byte on the profile (`AddressChangeCount` + `LastAddressChangeDateUtc`); moves 1–3 are immediate, the 4th waits 7 days from the last district change, then doubling. While a wait is active **every** address change is blocked (backend rejects, UI disables comboboxes with a countdown). On acceptance the derived electoral district, the current-election Candidate district and chat eligibility follow, and open ProposalVotes outside the new scope are deleted.

Reputation (see `docs/adr/0003-reputation-gated-proposal-approval.md`): a stored sbyte on the
profile starting at 1 (requiredName filled −128), clamped to [-128, 127], **referrals excluded**. +1 when the
user's proposal is accepted/published; −1 when a Pending proposal's counted net Disapproves−Approvals
reaches 3 (latch clears at net 2, repeatable, Pending only; ghost votes at reputation ≤ 0 count 0
both ways and snapshot their weight at act time). Negative reputation delays proposal creation by
|reputation| days from the latest of completion/last proposal/Admin change. Reputation ≥ 20 is a
Moderator (solo-publish, edit Published anywhere, soft-delete proposals, change dated end dates).
Admins can set any user's reputation absolutely (`PUT /users/{id}/reputation`, preset −127/1 or a
textbox value; no notification). Seeded Admin profiles start at 127 — reputation logic never
branches on isAdmin; Admin-created proposals store **no author**.

## Proposals: scope, approval, editing

- Every proposal is scoped to a **TERC territory node** (`ScopeLevel` Country/Voivodeship/District/Commune, `ScopeId` its code; City reserved, not yet offered) — never an electoral district. Reading is public; `ProposalVote` requires a Registered user whose current territory is the scope or inside it (ancestor-or-equal).
- Types: **Perpetual** (open indefinitely) or **Dated** (`EndDateUtc`); the type is immutable. The recorded author (user-created only) or a Moderator may change a Dated end date in any state (future reopens, past ends); Admins override anything (close/reopen any proposal).
- Visibility is separate from open/closed: user-created proposals start **Pending**, Admin/system ones **Published**. Pending publishes when creator snapshot weight + positive approver weights ≥ 2 with at least one positive other approver — or immediately when the creator is a Moderator (rep ≥ 20). Approvals are `ProposalApproval` records (one per user, switchable while Pending, snapshot weights, ghosts = 0); publication latches and grants the author +1 once.
- Editing title/description: Pending — in-scope Registered users with reputation > 0 (creator included, no exception at rep ≤ 0; it is the territory's proposal); Published — Moderators and Admins only. Scope never edits. Edits apply immediately; no revision history in v1. The author is never displayed (creator and Admin only; approvers vote blind).
- Creation gates (Registered users; Admin system creations exempt except title uniqueness): account ≥24h past registration completion; negative-reputation delay above; reputation ≥0 daily cap `min(5, 1 + rep/10)` per rolling 24h; title unique (trimmed/collapsed/lowercased) within the exact scope among non-hard-deleted rows. Optional markdown body + tags (max 10, ≤30 chars, normalized) on create/edit.
- Deletion: ordinary users/creators cannot delete. Moderators (and Admins) soft-delete (hidden/uncounted, restorable, no penalty — fired queue penalties stay). Admins hard-delete via the system (purge + votes/approvals, human author −10; no-author proposals penalise nobody).

## Candidates and elections

- Elections are **code records** (`CivicElections`: 2027 parliamentary first; add a record to start 2028/2031), not a table. The current election is the earliest record whose end is still future; at its end everything for that election freezes with votes retained for retrospection. No scheduler is needed — ended state is derived from the clock.
- A Candidate profile is **self-created by a Registered user for themselves** (admin on-behalf creation is gone), at most one per user per election, district auto-derived from their territory. Creation accepts `castVoteOnMe` (UI checkbox default on / API default true): the caller's CandidateVote create-or-moves to the new profile in the same save.
- Lifecycle (owner, current election, before it ends): update fields, withdraw (`IsActive=false`), reactivate (also un-deletes), delete (soft). While withdrawn/deleted the profile is hidden from search and its votes are **retained but uncounted** (voter balances derived available again); reactivation before election end restores counting. Voters are **emailed** on withdraw/delete (best-effort via `IMailService`; push is deferred) and see a released-vote banner in the points panel.
- `CandidateVote` (in the Candidate concern) is one per user **per election**; cast/move requires an active candidate of the current election **in the voter's own ElectoralDistrict** (district-changing address moves release the current vote). Support totals count only counted candidates (withdrawn ⇒ zeros) at `5 + referrals × value` per voter.
- Vote visibility: ProposalVote/CandidateVote carry a per-vote `IsPublic` (factory private, profile defaults in `PUT /profile/vote-visibility`, per-vote override on cast); public voter lists expose only public votes. Changes to any of ProposalVote/CandidateVote/sentiment within 30s of the last change are rejected.
- Candidate sentiment (ADR-0006): informational Like/Dislike (global, many candidates, optional note ≤2000 chars, row retained as None on withdraw). Identity is always private — aggregates only, no switch/setting — while notes are public unattributed (value + text). Only Admins (`Users.ManageReputation`) see authors and may edit/delete notes/votes; an Admin delete for abuse charges the author −5 reputation once per row. Moderators have no sentiment powers.

## Unit chats

Hybrid persistence (`InMemoryCivicChatStore`, ADR-0007): `voivodeship` and `electoral` rooms are a
process-local ring of the **last 10** messages (lost on restart). `district` and `commune` rooms
persist to no-header CSV files under `Civic:ChatDirectory` (default `<ContentRoot>/data/chat`), one
row per message as `unixSeconds,userIntId,"body"` (body always quoted), filename = zero-padded TERYT
code only (`0201.csv`, `0201011.csv`); files reload at startup and reads return the last 50. Chat
bodies reject CR/LF everywhere so one row is always one message; author names resolve from the stored
IntId at read time.

- Rooms: `voivodeship`, `district`, `commune` (TERC codes) and `electoral` (electoral district Guid).
- Reading is anonymous. Posting requires `Permissions.Civic.Chats.Post`, a completed registration,
  and is limited to admins or the caller's own voivodeship/powiat/commune/electoral district
  (resolved from the profile). Rooms are derived keys (`kind:id`) resolved against the Location
  tables — there are no chat tables; the first message lazily creates the in-memory room.
- Anti-spam: no two messages from the same author within 5 seconds unless another author posted in
  between (which resets the cooldown on both client and server).
- Max message: 255 characters **and** 255 UTF-8 bytes.
- Realtime: `CivicChatHub` mapped at `/api/v1/civic/realtime/chat`, anonymous-friendly (unlike the
  vendored `AppHub`). Posting goes through the HTTP endpoint; the hub only manages group membership
  and broadcasts `ChatMessageReceived`.

## API

Group: `api/v1/civic`, tagged `Civic`. The group deliberately has no `RequireAuthorization()`;
public browse stays anonymous and write endpoints gate themselves.

| Method | Route | Auth |
|--------|-------|------|
| GET | `/electoral-districts?search=` | anonymous |
| GET | `/electoral-districts/{id}` | anonymous |
| GET | `/territories/countries` | anonymous |
| GET | `/candidates?search=&electoralDistrictId=&pageNumber=&pageSize=&sortBy=&sortDir=` | anonymous |
| GET | `/candidates/{id}` | anonymous |
| POST | `/candidates` | JWT (self-service; handler checks Registered) |
| GET / PUT / DELETE | `/candidates/me` | JWT (own profile get/update/delete) |
| POST | `/candidates/me/withdraw` / `reactivate` | JWT (own profile) |
| PUT / DELETE | `/candidates/{id}/vote`, `/candidates/me/vote` | `Permissions.Civic.Candidates.Vote` |
| GET | `/candidates/{id}/support` | anonymous (public voters + myVoteIsPublic) |
| GET/POST/DELETE | `/candidates/{id}/sentiment` | anonymous read / `Candidates.Vote` cast+withdraw |
| GET | `/candidates/{id}/sentiment/notes` | anonymous (public anonymous notes) |
| GET | `/candidates/{id}/sentiment/admin` | `Users.ManageReputation` (attributed list) |
| PUT/DELETE | `/candidate-sentiment/{id}/note` | `Users.ManageReputation` (edit / delete −5 once) |
| DELETE | `/candidate-sentiment/{id}` | `Users.ManageReputation` (delete vote −5 once) |
| GET | `/proposals?...` / `/proposals/{id}` | anonymous (Published; Pending creator/approvers only) |
| GET | `/proposals/pending` | JWT (approval queue) |
| POST | `/proposals` | JWT (handler checks Registered/scope/delay; Admin ⇒ no author) |
| PUT | `/proposals/{id}` | JWT (handler checks edit rights) |
| POST | `/proposals/{id}/approval` | JWT (Pending only) |
| POST | `/proposals/{id}/vote` | `Permissions.Civic.Proposals.Vote` |
| PUT | `/proposals/{id}/end-date` | JWT (author/Moderator/Admin) |
| POST | `/proposals/{id}/close` / `reopen` | `Permissions.Civic.Proposals.Manage` |
| DELETE / POST restore / DELETE hard | `/proposals/{id}`, `/{id}/restore`, `/{id}/hard` | JWT Moderator/Admin; hard = `…Proposals.Manage` |
| GET | `/territories/districts/{districtCode}/communes` | anonymous |
| GET | `/territories/communes/{code}` | anonymous |
| POST | `/registration/step1` | anonymous |
| PUT | `/registration/step2` / `step3` | JWT + `X-Registration-Token` |
| GET | `/profile/me` | JWT |
| PUT | `/profile/vote-visibility` | JWT (per-type vote visibility defaults) |
| GET | `/proposals/{id}/voters` | anonymous (public voters only) |
| PUT | `/profile/territory` | JWT (address change) |
| GET | `/users/{userName}` | anonymous (public profile by handle: basic data, public votes listed, private votes only as counts, sentiment only as Like/Dislike totals; incomplete/erased handles 404) |
| PUT | `/users/{userId}/reputation` | `Permissions.Civic.Users.ManageReputation` |
| GET | `/chat/{kind}/{id}/messages` | anonymous |
| POST | `/chat/{kind}/{id}/messages` | `Permissions.Civic.Chats.Post` |
| GET | `/points/me` | JWT |
| PUT | `/points/referral-vote` | `Permissions.Civic.Points.VoteReferralValue` |

## Portal wiring

`clients/portal/src/api/civic.ts` mirrors the DTOs. Public GETs pass `{ skipAuth: true }`. The
voivodeship and powiat reference lists are **hardcoded** in `clients/portal/src/data/terc.ts`
(generated from the TERC CSV); only communes are fetched. Chat lives on the unit pages
(`/units/:kind/:code` and `/electoral-districts/:id`), not on a separate screen. The portal UI is
**Polish-only** (ADR-0005) while code, comments, and URL slugs stay English: canonical routes are
English (`/proposals`, `/candidates`, `/electoral-districts`, `/units`, `/register`, `/login`,
settings under `/app/settings`), Polish slugs redirect to them, and list pages default to the caller's Browsing scope
(`scopeMode=Mine` / own electoral district) with All/Same-level alternatives. Candidate routes
are `/candidates…` (portal pages `candidates.tsx`/`candidate-detail.tsx`); self-service candidate
creation lives on the candidates page, proposal creation + approval queue on the proposals page,
address change/reputation on the settings profile page (`address-change-panel.tsx`), and vote
visibility defaults on the settings privacy page. Every new
endpoint needs a matching client function and, when user-facing, a page + Playwright test.

## Permissions

`CivicPermissions.All` is registered by `CivicModule.ConfigureServices` via `PermissionConstants.Register`.
Voting (proposals, candidates), chat posting, the referral-value vote, proposal/candidate
creation and profile updates are **basic** permissions so every signed-in account gets them;
`Proposals.Manage` and `Users.ManageReputation` are Admin-only (non-basic). Add new entries to both
the constants class and the `All` list, then gate the endpoint. "Moderator" is not a permission:
it is reputation ≥ 20, checked in handlers from the stored value.

## Tests

`src/Tests/Civic.Tests` covers domain invariants (`Proposal`, `CivicUserProfile`, `ReferralPointVote`,
`CandidateVote`, reputation/address-change evaluator rules), the chat store/cooldown, the TERC CSV
parser and every validator.
Handler/endpoint behaviour (one-person-one-vote, 401/403, paging, referral flow) belongs in
`src/Tests/Integration.Tests` — see `integration-testing.md`.
