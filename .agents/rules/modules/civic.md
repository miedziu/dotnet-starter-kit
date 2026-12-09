# Civic module

Owned module (`src/Modules/Civic/`). The product's domain: TERC territories, the 41 electoral
districts, candidate/representative profiles, proposals and voting, unit chats, three-step
registration, referral points and representative support.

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

`Representative.ElectoralDistrictId` points at the 41-row `ElectoralDistricts` table. A TERC
`District` optionally maps to one electoral district via `District.ElectoralDistrictId` (populated
from `Data/Seed/powiaty_okregi.csv`), which is how a user's own electoral chat is derived at
registration.

## Data

- Schema: `civic` (`CivicDbContext.Schema`).
- Raw source table: `public.teryt_terc` (`woj, pow, gmi, rodz, nazwa`), created by the migration and
  populated from the committed CSV. The normalised tables can always be rebuilt from it.
- Seed files (copied next to the binary):
  - `Data/Seed/teryt_terc.csv` — UTF-8, semicolon, header
    `WOJ;POW;GMI;RODZ;NAZWA;NAZWA_DOD;STAN_NA`. Column 5 is the display name.
  - `Data/Seed/powiaty_okregi.csv` — `powiatCode;electoralDistrictNumber`.
- `CivicSeedData` seeds the 41 electoral districts and starter proposals idempotently, then runs
  `TercSeed.SeedAsync`. Missing CSVs log a warning and leave the tables empty instead of failing
  startup.
- Aggregates are `AggregateRoot<Guid>` / `BaseEntity<int>` + `ISoftDeletable` where applicable;
  indexes are filtered on `"IsDeleted" = FALSE`.
- Migration folder: `src/Host/FSH.Starter.Migrations.PostgreSQL/Civic/`.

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

Referral points: only **referrer users** earn, one level deep, **full current value per referral**. A
new referred user may have up to ten referrer users (`Referrals` is keyed by `(ReferrerUserIntId,
NewReferredUserIntId)`). Internal Civic references to users use the profile's `IntId` (int, database generated); the Guid profile id remains the external/public id (JWT subject, DTOs, routes), as do
`RepresentativeId`/`ProposalId` on vote rows. The value starts at 10; users vote 10–20 (`ReferralPointVote`); after **more than 10** votes the value becomes the rounded average, clamped to 10–20. Points are  **not** stored: balances and representative vote weights are derived from `referrals × currentValue`
(counted per referrer user). A user has at most one `RepresentativeVote`; casting moves it, withdrawing
deletes it, and the whole balance is committed at once.

## Unit chats

In-memory only (`InMemoryCivicChatStore`): a process-local ring buffer of the **last 10** messages
per room. Nothing is persisted, so a restart (or another instance) loses the transcript — acceptable
for MVP and called out here on purpose.

- Rooms: `voivodeship`, `district`, `commune` (TERC codes) and `electoral` (electoral district Guid).
- Reading is anonymous. Posting requires `Permissions.Civic.Chats.Post` and is limited to admins or
  the caller's own voivodeship/powiat/commune/electoral district (resolved from the profile).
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
| GET | `/representatives?search=&electoralDistrictId=&pageNumber=&pageSize=&sortBy=&sortDir=` | anonymous |
| GET | `/representatives/{id}` | anonymous |
| POST | `/representatives` | `Permissions.Civic.Representatives.Create` |
| GET | `/proposals?...` / `/proposals/{id}` | anonymous |
| POST | `/proposals` | `Permissions.Civic.Proposals.Create` |
| POST | `/proposals/{id}/vote` | `Permissions.Civic.Proposals.Vote` |
| GET | `/territories/districts/{districtCode}/communes` | anonymous |
| GET | `/territories/communes/{code}` | anonymous |
| POST | `/registration/step1` | anonymous |
| PUT | `/registration/step2` / `step3` | JWT + `X-Registration-Token` |
| GET | `/profile/me` | JWT |
| GET | `/chat/{kind}/{id}/messages` | anonymous |
| POST | `/chat/{kind}/{id}/messages` | `Permissions.Civic.Chats.Post` |
| GET | `/points/me` | JWT |
| PUT | `/points/referral-vote` | `Permissions.Civic.Points.VoteReferralValue` |
| PUT / DELETE | `/points/representative-vote` | `Permissions.Civic.Representatives.Vote` |
| GET | `/points/representatives/{id}` | anonymous |

## Portal wiring

`clients/portal/src/api/civic.ts` mirrors the DTOs. Public GETs pass `{ skipAuth: true }`. The
voivodeship and powiat reference lists are **hardcoded** in `clients/portal/src/data/terc.ts`
(generated from the TERC CSV); only communes are fetched. Chat lives on the unit pages
(`/units/:kind/:code` and `/electoral-districts/:id`), not on a separate screen. Every new endpoint
needs a matching client function and, when user-facing, a page + Playwright test.

## Permissions

`CivicPermissions.All` is registered by `CivicModule.ConfigureServices` via `PermissionConstants.Register`.
Voting (proposals, representatives), chat posting and the referral-value vote are **basic** permissions
so every signed-in account gets them. Add new entries to both the constants class and the `All` list,
then gate the endpoint.

## Tests

`src/Tests/Civic.Tests` covers domain invariants (`Proposal`, `CivicUserProfile`, `ReferralPointVote`,
`RepresentativeVote`), the chat store/cooldown, the TERC CSV parser and every validator.
Handler/endpoint behaviour (one-person-one-vote, 401/403, paging, referral flow) belongs in
`src/Tests/Integration.Tests` — see `integration-testing.md`.
