# Referral semantics adapted from `democ_` `my2` into Civic

The canonical referral behaviour was developed in the older `democ_` repo on branch `my2` (Identity module, dashboard client, cumulative multi-referrer user capture in `localStorage`, no points). In this repo those semantics are implemented in the Civic module and portal instead, because Identity is a vendored upstream module, the public handle and points live in Civic, and `my2`'s `IntId` user keys do not exist here — while two `my2` behaviours that look like defects are deliberate: the stored referrer user list is never cleared, so later registrations in the same browser inherit it and leave an identical referrer user set as a duplicate-account signal, and the post-registration highlight names the last frontend-stored referrer user without any backend existence check.

## Considered Options

- **Literal port of the `my2` Identity implementation** — rejected: it would mean editing a vendored module and importing the `IntId` refactor, for behaviour that Civic can express against Guid profile ids.
- **Clearing the stored referrer user list after registration** — rejected: successor accounts in the same browser would lose the identical referrer user set that makes duplicate accounts recognisable.
- **Verifying the highlighted referrer user against the backend before toasting** — rejected: `my2`'s flow is frontend-only by design (it never worked in `my2` because the setter had no caller; here it is wired at registration completion).

## Consequences

Points stay derived (`referrals × currentValue`, full value to each of up to ten referrer users). Referral rows are created at registration step 1, as in `my2`, so a registration abandoned after step 1 still credits its referrer users — accepted deliberately, since those rows are also the duplicate-account signal. There is no read surface for referrer user sets — duplicate detection is manual comparison of the recorded rows. Internal Civic references to users use the profile's `IntId` (like `my2`), keeping the Guid as the external/public id.
