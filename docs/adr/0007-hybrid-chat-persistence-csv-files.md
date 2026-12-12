# Unit chats split persistence: in-memory large rooms, CSV files for local rooms

Country, Voivodeship, and ElectoralDistrict chat rooms stay in the process-local in-memory store (last 10 messages, lost on restart). District (powiat), Commune (gmina), and future City rooms persist to server-side no-header CSV text files named by zero-padded TERYT code only, one message per row as `unixSeconds,userIntId,"body"` with the body always quoted and CR/LF rejected in chat bodies, so room identity derives from the filename and parsing stays trivial.

## Considered Options

- Persist every room in Postgres tables — rejected for now: local rooms are the durable record users expect to revisit, while large rooms are ephemeral chatter; full DB chat is a larger schema/retention commitment.
- JSON Lines files — rejected: larger per row and the explicit product choice was minimal CSV; JSONL remains the fallback if bodies ever need structure.
- In-memory everywhere (status quo) — rejected: powiat/gmina transcripts must survive restarts once cities arrive.

## Consequences

- File directory is deployment state: single-instance local volume assumed; multi-instance hosting would need a shared volume or a later move to DB storage.
- Author handles are resolved from stored user IntIds at read time; the file stores no room fields and no display names.
