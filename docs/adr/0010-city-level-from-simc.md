# City level: SIMC localities below communes

A fourth TERC/SIMC territory level, **City** in code/API/domain and *Miejscowość* in the portal UI, sits below the commune (gmina). Its entities are independent SIMC localities (`RM=01` villages, `RM=96` towns) plus Warsaw districts (`RM=95`, woj 14 / pow 65) and delegatury (`RM=98` for woj 2 / pow 64, 10 / pow 61, 12 / pow 61, and 30 / pow 64 — Kraków, Łódź, Poznań, Wrocław). Rows whose `SYM` differs from `SYMPOD` are subordinate and skipped; unsupported kinds (`00`, `02`, `03`, `04`, `05`, `06`, `07`, `99`) are rejected. When two rows in one commune share a name and kind, the lower `SYM` is kept and the other skipped. The source is a committed filtered extract of the GUS SIMC snapshot `STAN_NA=2026-01-01` (`Data/Seed/simc_cities_filtered.csv`, 44 702 rows), not the full 101 865-row file. The natural key of `City` is the 7-digit SIMC `SYM`; `IGlobalEntity` applies as for every Civic entity.

Communes in TERC are filtered to those with at least one City row: `RODZ=3` (724 collective communes with no localities) drops out, while `RODZ=4/5` with localities and `RODZ=8/9` remain. Commune labels use `NAZWA_DOD` in parentheses only when two or more remaining communes in the same powiat share a name (`gmina miejska` for type 1, `gmina wiejska` for type 2, `miasto` for 4, `obszar wiejski` for 5, `dzielnica` for 8, `delegatura` for 9); otherwise the bare name is used.

A profile requires voivodeship and district; commune and city are optional. On a commune with exactly one city, the backend auto-fills `CityCode`, the picker locks the city select, the breadcrumb hides the city segment, no separate city page exists (redirect to the commune), and no City scope or chat posting exists. On a commune with two or more cities the city stays optional, can be picked to obtain a city scope, and has its own chat. City scope and city-chat posting apply only to an exact resident (`profile.CityCode == scopeId`) of a multi-city commune. Changing only the city (or moving between communes in the same electoral district) is not an address change for `AddressChangeEvaluator`, but open votes outside the new scope are deleted.

## Considered Options

- A threshold-based synthetic level derived from TERC `RODZ`/population/name — rejected: the register already distinguishes each independent locality; TERC alone cannot represent multiple cities per commune.
- Offering every SIMC row (including subordinate localities, housing estates and streets) — rejected: pickers would contain non-independent units; only the four supported RM kinds are useful as a territory level.
- Symlink/prefix-free CSV file names for city chat rooms — rejected: both SIMC and TERC commune codes are seven digits; the `city-` prefix keeps persisted files unambiguous (see ADR-0007).
- Reusing old commune codes or migrating existing databases in place — rejected: existing environments are reseeded from scratch; unstored old codes have no mapping.

## Consequences

- `CommuneDto` carries `CityCount`; `GetCommunesByDistrict` excludes TERC communes without cities (including all `RODZ=3`); `2211025` (Jastarnia rural area) may disappear from the picker — accepted.
- Existing databases need a fresh seed/reset; the SIMC file is seeded only when the `Cities` table is empty.
- City chat rooms persist as `city-{code:D7}.csv` and expose only the `city` kind through `CivicChatRoomResolver` and the hub/HTTP endpoints; they are never postable for single-city communes.
- The full answer key for the app lives in `GLOSSARY.md` (City) and the domain test suites (`CitySeedTests`, `TerritoryRulesTests`).
