# Civic stays one FSH module organised into six internal concerns

Civic contains eight feature areas in one module, database and project, which makes it hard to navigate and develop in pieces, but splitting it into six FSH modules with separate DbContexts was rejected because handlers legitimately need performant cross-area queries and one developer owns all of it. We therefore keep a single registered `Modules.Civic` module — one `CivicDbContext`, one `civic` schema, `IntId` as the internal user key — reorganised internally into Location, User, Proposal, Candidate, Points and Chat concerns (in that refactoring order), with cross-concern LINQ joins allowed inside the shared context; the folder seams are the future extraction path if concerns ever need independent deployment.

## Considered Options

- **Six FSH modules, each with its own DbContext/schema, referencing each other only via Contracts** — rejected: EF Core cannot join across DbContexts in a single query, so the cross-area reads this domain needs (balances over votes, district rosters over candidates, vote deletion on address change) would degrade to manual or raw-SQL joins, and registration/migration overhead per module buys nothing for a single-developer monolith.
- **Six module projects over a shared-kernel DbContext** — rejected for now: migration snapshot ownership, Points↔Candidate dependency cycles, and architecture-boundary friction make it the most complex option; it remains the possible intermediate step if the concerns ever must become modules.
- **Keep the current flat layout** (one flat `Domain/`, `Data/Configurations/`, Contracts DTOs and permissions shared by all areas) — rejected: that flatness, not the module count, is the navigability problem being fixed.

## Consequences

- Migrations are split by concern into five sequential initials — `InitialCivicLocation`, `InitialCivicUser`, `InitialCivicProposal`, `InitialCivicCandidate`, `InitialCivicPoints` — replacing the single `InitialCivic` snapshot as a fresh baseline (existing data is seed-only and recreated). Chat gets no migration: its rooms are derived keys resolved against Location tables and its messages live in the in-memory store (last 10 per room, process-local), so there are no chat tables to create.
- CandidateVote belongs to the Candidate concern (candidate profiles, cast/move/withdraw, support totals, election freezing); the Points concern owns Base/Referral points, referrals and balance derivation, reading CandidateVote through the shared context.
- Routes stay under one `/api/v1/civic/<domain>/…` umbrella and the portal API splits per concern, but there is still exactly one module registration, one DbContext and one schema — `Civic*` names are concern/namespace names, not module projects.
