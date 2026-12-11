# Identity IntId is the internal user key; Guid stays external

This supersedes the IntId part of ADR-0001 (referral semantics there are unchanged). ADR-0001 rejected importing `my2`'s IntId refactor because it meant editing the vendored Identity module for behaviour Civic could express with a Guid profile id plus a Civic-generated `IntId`. We now deliberately take the narrower half of that rejected option: `identity.Users` gains a database-generated unique `IntId`, and `CivicUserProfile` is keyed by that same int (copied at registration) instead of by a Guid column of its own. The goal is schema order — one int origin for every internal user reference, an int PK on the profile, and real `Restrict` FKs from Civic vote/referral/candidate rows — not a change of external identity: the string/Guid Identity id remains the JWT subject and the id in DTOs and routes, and databases are recreated from seed, so existing migrations can be rewritten in place.

## Considered Options

- **Keep the ADR-0001 dual key** (Civic-generated `IntId` plus Guid profile PK shared with Identity) — rejected: two independent sequences, a `uuid` PK on the profile, and no PK to FK against.
- **Literal port of the `my2` Identity implementation** (Identity FKs keyed to the `IntId` alternate key, `IntId` claim in JWTs, `GetIntUserId()` in BuildingBlocks) — rejected: far wider Vendor/BuildingBlocks breakage than the benefit, and it would disclose the internal sequential id to every token holder.
- **Carrying IntId in the JWT as an extra claim while keeping Guid as `sub`** — rejected: it would remove the server-side Guid→IntId lookup on the signed-in path, but the internal id must not be known to the user; the resolver lookup is one PK query and stays server-only.

## Consequences

- `FshUser.IntId` is internal-only: never emitted in JWTs, DTOs, routes or frontend code. Cross-module resolution goes through the Identity contract `IUserIntIdResolver` (string↔IntId, both directions); `RegisterAsync` and `UserDto` are unchanged.
- `CivicUserProfile` drops its Guid column entirely (no link column either): PK = copied Identity IntId, `ValueGeneratedNever`. `Candidate` likewise drops its Guid owner copy.
- Civic tables reference the profile PK with real `Restrict` FKs; there is deliberately no FK between the `civic` and `identity` schemas (equality by convention, as in Billing's `RequestedBy`), and no cascade deletes — there is no profile erasure/anonymisation flow in this change, since anonymising in place without deleting history is a separate, legally-gated feature.
- The change is baked into the existing migrations (rewritten initials, no new migration files) under the repo's recreate-from-seed database model, and the vendored Identity edit is the accepted, documented exception to the pristine-upstream rule.
