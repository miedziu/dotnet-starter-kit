# Civic module

Owned module (`src/Modules/Civic/`). Electoral districts, candidate/representative profiles, and
(in progress) demands + voting. Source of truth for the portal's public API.

## Tenancy

The product is **single-tenant** (platform tenant `root`). Every Civic entity implements
`FSH.Framework.Core.Domain.IGlobalEntity`, so `BaseDbContext` skips tenant isolation: no `TenantId`
column, no tenant query filter. `GlobalEntityConventionTests` fails the build if a new entity in
`FSH.Modules.Civic` forgets the marker.

Do **not** model districts as tenants. A district is an aggregate (`District`, numbers 1-41,
`Code = "PL-{n:D2}"`), not an isolation boundary.

## Data

- Schema: `civic` (`CivicDbContext.Schema`).
- `District` — reference data, seeded once by `CivicDbInitializer` / `CivicSeedData` (41 rows,
  idempotent: the seed no-ops when the table is non-empty).
- `Representative` — belongs to a district **by id only**. No navigation properties between
  aggregates.
- Both are `AggregateRoot<Guid>` + `ISoftDeletable`; `DeletedBy` uses a length limit, indexes are
  filtered on `"IsDeleted" = FALSE`.
- Migration folder: `src/Host/FSH.Starter.Migrations.PostgreSQL/Civic/`.

## API

Group: `api/v1/civic`, tagged `Civic`.

| Method | Route | Auth |
|--------|-------|------|
| GET | `/districts?search=` | anonymous |
| GET | `/districts/{id}` | anonymous |
| GET | `/representatives?search=&districtId=&pageNumber=&pageSize=&sortBy=&sortDir=` | anonymous |
| GET | `/representatives/{id}` | anonymous |
| POST | `/representatives` | `Permissions.Civic.Representatives.Create` + idempotency |
| GET | `/demands?search=&pageNumber=&pageSize=&sortBy=&sortDir=` | anonymous |
| GET | `/demands/{id}` | anonymous |
| POST | `/demands` | `Permissions.Civic.Demands.Create` + idempotency |
| POST | `/demands/{id}/vote` | `Permissions.Civic.Demands.Vote` (body `{ "voted": true\|false }`) |

Public browse must stay anonymous — the portal shows districts and candidates before sign-in.
Write endpoints gate themselves with `RequirePermission`; the group deliberately has no
`RequireAuthorization()`.

Search is paged (`PagedResponse<T>`, max page size 100) and sort keys are an allow-list (`name`,
`district`, `created`) with a safe default. Only `IsActive` representatives are public.

## Demands and voting

- `Demand` (`Title`, `Description`, `IsOpen`, `CreatedAtUtc`) is an aggregate; `DemandVote`
  (`DemandId`, `UserId`, `CreatedAtUtc`) records one vote per account.
- One person, one vote: the handler checks for an existing vote for a friendly response and a
  unique `(DemandId, UserId)` index wins any concurrent race. Withdrawing deletes the row.
- `DemandDto.HasVoted` is `false` for anonymous callers; `VoteCount` is always the true total.
- `Permissions.Civic.Demands.Vote` is a **basic** permission, so every signed-in account can vote.
  Listing and reading demands stay anonymous.
- Three starter demands are seeded (`CivicSeedData.BuildDemands`) so a fresh install has something
  to vote on; the seed only inserts when the table is empty.

## Portal wiring

`clients/portal/src/api/civic.ts` mirrors the DTOs. Public GETs pass `{ skipAuth: true }`. Every new
Civic endpoint needs a matching client function and, when user-facing, a page + Playwright test.

## Permissions

`CivicPermissions.All` is registered by `CivicModule.ConfigureServices` via `PermissionConstants.Register`.
Add new entries to both the constants class and the `All` list, then register the endpoint gate.

## Tests

`src/Tests/Civic.Tests` covers the domain invariants (`Demand` lifecycle) and every validator.
Handler/endpoint behaviour (one-person-one-vote, 401/403, paging) belongs in
`src/Tests/Integration.Tests` — see `integration-testing.md`.
