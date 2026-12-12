# Candidate sentiment votes are private, their notes public and unattributed

Alongside the points-committing CandidateVote, a Registered user may record an informational Like/Dislike (Candidate sentiment vote) on any Candidate, optionally with a note of up to 2,000 characters. The vote's identity is always private with no visibility switch — only aggregates are shown — but a note, when present, is published unattributed (Like/Dislike + text only). Only an Admin (Users.ManageReputation) can see the author or edit/delete the note or vote, and an Admin deletion for abuse applies a −5 Reputation penalty to the author; Moderators and the candidate owner have no sentiment-moderation powers.

## Considered Options

- Fully private sentiment including notes visible only to the candidate owner — rejected: notes are civic feedback meant to be read publicly, like the original site's trust commentary.
- Public attributed sentiment lists (original jawność model) — rejected: attributed dislike notes expose the voter to retaliation and benchmark pressure the private-identity rule exists to prevent.
- Moderator moderation parity with proposals — rejected: sentiment moderation is identity-revealing, so it is kept to Admin only.

## Consequences

- Public candidate pages carry anonymous criticism that only Admins can trace; takedown requests route to Admins, not Moderators or the candidate.
- Deleting a sentiment is a reputation event (−5), so Admin delete endpoints must be explicit, permission-gated, and auditable.
