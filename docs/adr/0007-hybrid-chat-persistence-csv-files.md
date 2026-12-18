# Unit chats split persistence: in-memory large rooms, CSV files for local rooms

Country, Voivodeship, and ElectoralDistrict chat rooms stay in the process-local in-memory store (last 10 messages, lost on restart). District (powiat), Commune (gmina), and City (miejscowość — multi-city communes only, ADR-0010) rooms persist to server-side no-header CSV text files, one message per row as `unixSeconds,userIntId,"body"` with the body always quoted and CR/LF rejected in chat bodies, so room identity derives from the filename and parsing stays trivial. District and commune files are named by their zero-padded TERYT code (`0201`, `0201011`); city files carry a `city-` prefix and zero-padded SIMC code (`city-0809065`), because SIMC and TERC codes are both seven digits.

## Considered Options

- Persist every room in Postgres tables — rejected for now: local rooms are the durable record users expect to revisit, while large rooms are ephemeral chatter; full DB chat is a larger schema/retention commitment.
- JSON Lines files — rejected: larger per row and the explicit product choice was minimal CSV; JSONL remains the fallback if bodies ever need structure.
- In-memory everywhere (status quo) — rejected: powiat/gmina transcripts must survive restarts once cities arrive.

## Consequences

- File directory is deployment state: single-instance local volume assumed; multi-instance hosting would need a shared volume or a later move to DB storage.
- Author handles are resolved from stored user IntIds at read time; the file stores no room fields and no display names.
