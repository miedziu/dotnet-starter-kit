# Civic Platform

The 1Polska civic platform: territorial units, electoral districts, candidates, proposals and voting, and three-step registration with referral points.

## Language

**Referrer user**:
A **Registered user** whose referral link was used by a **New referred user** when registering.
_Avoid_: Inviter, referral code owner, referrer

**New referred user**:
A new user who registered using one or more **Referrer users**' links.
_Avoid_: Invitee, referred user

**Referral**:
The recorded relationship between a **Referrer user** and a **New referred user**.
_Avoid_: Referral code — there is no separate code; the identifier is the Referrer user's username.

**Referral points**:
Points a **Referrer user** earns for each **Referral**, derived from the Referral count and the current referral value rather than stored.
_Avoid_: Stored points, balance history

**Base points**:
Five points a **Registered user** receives on completing registration, in addition to their **Referral points**.
_Avoid_: Starting balance

**Duplicate account**:
An additional account created by the same person as an existing account.
_Avoid_: Second account, alt account

**Proposal**:
A civic proposal (title and description) scoped to a **Territory**, either always open or open until its end date, that **Registered users** belonging to that **Territory** can vote on, one account per vote.
A **Registered user** may create a **Proposal** only once their account is at least 24 hours old, at most a daily number scaled by **Reputation**, with a title unique within its **Territory** scope; its author is not displayed. When an Admin or the system creates a **Proposal**, it has no author. The portal's Polish UI label is _Postulat_, a translation only — not the original 1Polska site's Postulate, whose creation, scope, and voting rules differ.
_Avoid_: Demand (the former name), Petition, Initiative, Postulate (original-site term, not equivalent)

**Pending proposal**:
A **Proposal** that has not yet been approved for publication, visible only to its creator and eligible approvers in its **Territory**.
_Avoid_: Queued proposal, hidden proposal

**Published proposal**:
A **Proposal** that has passed approval and is publicly visible.
_Avoid_: Approved proposal unqualified

**Territory**:
A territorial unit a person belongs to by where they live, or a **Proposal** is scoped to: the Country, a Voivodeship, a TERC District (powiat), or a Commune (later a City).
_Avoid_: Unit (portal UI label only), District unqualified, ElectoralDistrict (elections only)

**Address change**:
A **Registered user**'s move to a different **Territory**; a move that changes **ElectoralDistrict** is the kind that is counted and increasingly delayed.
_Avoid_: Relocation, address edit

**ElectoralDistrict**:
One of the 41 electoral districts a **Candidate** stands in, used for elections only — never for scoping a **Proposal**; a person's **ElectoralDistrict** is derived from their TERC District. The portal's Polish UI label is _Okręg wyborczy_, a translation only — not the original 1Polska site's Constituency, which could also scope a Postulate or Representative.
_Avoid_: District unqualified, Constituency (original-site term, not equivalent)

**Election**:
A separately configured national election, such as the 2027 parliamentary elections; a **Candidate** profile and the **CandidateVote**s for it belong to one **Election**.
_Avoid_: ElectoralDistrict (a district within an **Election**)

**Registered user**:
A person who has completed registration, belongs to a **Territory**, has a handle, and can vote; being a **Registered user** alone does not make them a **Candidate**.
_Avoid_: Civic user, normal user, citizen, person, user unqualified

**Candidate**:
A person who can be voted for, standing in the **ElectoralDistrict** derived from their **Territory** in one **Election**; a Candidate profile is created by a **Registered user** for themselves, at most one per **Registered user** per **Election**. The portal's Polish UI label is _Reprezentant_, a translation only — not the original 1Polska site's Representative, whose voting and creation rules differ.
_Avoid_: Representative (the former name; also the original-site term, not equivalent)

**ProposalVote**:
The vote a **Registered user** casts on a **Proposal** in scope of their **Territory**, one per account, while voting on that **Proposal** is open; if the **Registered user** moves out of that scope while it is open, the vote is deleted.
_Avoid_: Vote unqualified

**ReferralPointVote**:
A **Registered user's** vote for the current value of **Referral points**.
_Avoid_: Vote unqualified, points vote

**CandidateVote**:
A **Registered user's** committed vote of all their points — **Base points** and **Referral points** — to a single **Candidate** in their own **ElectoralDistrict**.
_Avoid_: Vote unqualified, support, RepresentativeVote (the former name)

**Candidate sentiment vote**:
An informational Like or Dislike recorded by a **Registered user** on a **Candidate**, optionally with a note of at most 2,000 characters, separate from the **CandidateVote** and moving no points. The vote itself is always private and appears only in aggregates; its note, if present, is public without author attribution — only an Admin can see the author.
_Avoid_: Vote unqualified, **CandidateVote**, trust vote

**Released-vote email**:
An email to each **Registered user** whose **CandidateVote** became uncounted because their **Candidate** was withdrawn or deleted, notifying them their vote is released.
_Avoid_: Voter notification, voter unqualified, support

**Reputation**:
A **Registered user's** standing score starting at 1, bounded between -128 and 127, gained when their proposal is accepted and lost when a queued proposal of theirs draws many Disapproves; referrals do not affect it, and a bot-like registration starts at -128.
_Avoid_: Referral points, Points balance

**Moderator**:
A **Registered user** with **Reputation** of at least 20, trusted to publish their own proposals alone, edit **Published proposal**s in any **Territory**, and soft-delete proposals.
_Avoid_: Admin (a separate permission)

**Ghost vote**:
An approval or Disapprove recorded on a **Pending proposal** by a **Registered user** with **Reputation** of 0 or less; it is retained but counts as zero.
_Avoid_: Shadow vote, negative vote

**Vote visibility**:
Whether a **Registered user's** **ProposalVote** or **CandidateVote** is shown publicly attributed to them, or only counted in aggregates. The voter chooses per vote, defaulting to their setting for that kind of vote; a **Candidate sentiment vote** is always private and aggregate-only, never a visibility choice.
_Avoid_: Public vote / private vote unqualified (say whose choice and which default applies)

**Browsing scope**:
The **Territory** level or **ElectoralDistrict** currently being viewed — by default the viewer's own chain and district, optionally a specific Territory, the same level anywhere, or everything. It decides what lists and searches show by default; it never changes a **Registered user**'s home **Territory** and grants no voting eligibility.
_Avoid_: Territory switch (implies moving home), address change

**Data controller** (PL: _Administrator danych_):
The party deciding the purposes and means of processing **Registered users**' personal data, named in the privacy policy with a contact address for data-protection matters.
_Avoid_: Admin (a platform permission, not the controller role), operator

**Erasure** (PL: _prawo do zapomnienia_):
The fulfilment of a **Registered user**'s request to be forgotten: after the **Grace period**, their identifying personal data is removed, their **Candidate** profile disappears entirely, and content that remains is no longer attributable to them. Erasure is not the same as deactivation.
_Avoid_: Delete account, account removal (say erasure when the forgetting is complete)

**Grace period** (PL: _okres karencji_):
The 30 days between a **Registered user** requesting erasure and its completion, during which the account is inactive, its public profile is hidden, and signing in again cancels the request.
_Avoid_: Cooling-off, cancellation period

**Erased user** (PL: _Usunięty użytkownik_):
The unattributable remainder left after an **Erasure**: one per erased **Registered user**, never a single shared placeholder for many people. Content attributed to an **Erased user** cannot be traced back to the person.
_Avoid_: User 0, system user, anonymous account

**Document acceptance**:
A **Registered user**'s recorded acceptance of a specific version of the terms and privacy policy, captured at registration; for changes notified by email, continued use counts instead.
_Avoid_: Consent (no marketing consent exists), checkbox

**Supported culture**:
A specific culture tag (such as `pl-PL`) the API will negotiate for a request. Being supported says nothing about translation coverage: a message with no translation into that culture falls back to English.
_Avoid_: Fully translated language, available language unqualified
