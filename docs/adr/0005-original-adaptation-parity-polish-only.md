# Portal adapts the original 1Polska on the current stack, Polish UI with English URLs

The original `asgraf/1polska` site (CakePHP/PHP, last product commit 2020) is the parity target for public pages, Polish copy, and working workflows, but it is adapted onto this repo's .NET Civic module and React portal rather than cloned pixel-for-pixel or revived as PHP. The current Civic domain stays canonical where the original is silent or contradictory (TERC Territory, three-step registration, referral points/reputation, proposal approval, unit chats), original working behavior wins where sources conflict, and the original's dead/broken features (social login, vote-history routes, orphaned vote-overflow screen) are excluded. The portal ships a Polish-only UI (`pl-PL` strings); code, comments, and URL slugs remain English (`/login`, `/proposals`, …), with Polish slugs redirecting to the English canonical routes.

## Considered Options

- Exact visual/behavior clone on the current stack, replacing conflicting current features — rejected: it would discard adopted Civic semantics (ADRs 0001–0004) for a 2020 Bootstrap surface.
- Resurrect the PHP/CakePHP app — rejected: unmaintained stack, no migrations/seed in-repo, production data absent.
- Polish-primary with English secondary locale — rejected in favor of Polish-only UI: the audience is Polish civic users and a second locale doubles every string; URLs nevertheless stay English so code/routes remain one language.

## Consequences

- "Resemblance to the original" is judged on pages, copy, and workflows, not on Bootstrap-era pixels.
- Territory-scoped relevance (browsing scope) replaces the original's global district map as the primary navigation; nothing is access-blocked.
