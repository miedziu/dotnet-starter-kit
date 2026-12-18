# Civic Platform

The 1Polska clone civic voting platform: proposals, candidates, primaries in electoral districts.

## Language

### Registration and account

**Signed-in account**:
An account that has signed in but may not yet have completed registration; an _Anonymous visitor_ holds no account and can only browse public content, while only a **Registered user** can vote, post, or create.
_Avoid_: **Registered user** unqualified, signed-in user unqualified

**Three-step registration**:
The three steps to becoming a **Registered user**: creating the account, choosing a home **Territory**, then completing the public **Civic profile** with a **Handle**. After the first step the account exists but is not yet a **Registered user**; the chosen **Territory** derives the **ElectoralDistrict**.
_Avoid_: Sign-up unqualified, registration completed after step one

**Registered user**:
A person who has completed **Three-step registration**, belongs to a **Territory**, has a **Handle**, and can vote; being a **Registered user** alone does not make them a **Candidate**.
_Avoid_: Civic user, normal user, citizen, person, user unqualified

**Handle**:
A **Registered user**'s public, unique, self-chosen name on their **Civic profile**, and the identifier in their **Referral link**; it is neither the generated Identity username nor the display name.
_Avoid_: Username unqualified, display name

**Civic profile**:
A **Registered user**'s Civic identity: home **Territory**, derived **ElectoralDistrict**, **Reputation**, and vote-visibility defaults. It is neither a **Candidate** profile (the public candidacy) nor the Identity profile (account name, email and photo).
_Avoid_: Profile unqualified

**Duplicate account**:
An additional account created by the same person as an existing account.
_Avoid_: Second account, alt account

**Bot-like registration**:
A registration flagged as bot-like at sign-up, starting with **Reputation** −128 — distinct from the −127 preset an **Admin** may later apply.
_Avoid_: Bot (a person), fake user, **Duplicate account**


### Roles and platform

**Admin**:
The platform role trusted beyond a **Moderator**: an **Admin** may close and hard-delete **Proposal**s, moderate **Sentiment note**s, set a **Registered user's** **Reputation**, and post in any **Territory chat**. **Admin** standing comes from the role, never from **Reputation**.
_Avoid_: **Moderator**, **Data controller** (the controller is a legal role, not this platform role)

**Moderator**:
A **Registered user** with **Reputation** of at least 20, trusted to publish their own proposals alone, edit **Published proposal**s in any **Territory**, and soft-delete proposals.
_Avoid_: **Admin** (a separate role, not earned through **Reputation**)

**Reputation**:
A **Registered user's** standing score starting at 1, bounded between −128 and 127, gained when their proposal is accepted and lost when a queued proposal of theirs draws many Disapproves. It is also lost when an **Admin** hard-deletes their proposal (−10) or moderates their **Candidate sentiment vote** or **Sentiment note** (−5), and an **Admin** may set it to an absolute value without notifying the user; referrals do not affect it, and a **Bot-like registration** starts at −128.
_Avoid_: **Referral points**, **Points balance**

**Ghost vote**:
An approval or Disapprove recorded on a **Pending proposal** by a **Registered user** with **Reputation** of 0 or less; it is retained but counts as zero.
_Avoid_: Shadow vote, negative vote

**Tenant**:
The single platform tenant (`root`) under which all Civic data lives. A **Territory** or **ElectoralDistrict** is never a **Tenant** — there is no tenancy per district or per territory.
_Avoid_: District or territory as a tenant


### Referrals and points

**Referrer user**:
A **Registered user** whose **Referral link** was used by a **New referred user** when registering.
_Avoid_: Inviter, referral code owner, referrer

**New referred user**:
A new user who registered using one or more **Referrer users**' links.
_Avoid_: Invitee, referred user

**Referral**:
The recorded relationship between a **Referrer user** and a **New referred user**.
_Avoid_: Referral code — there is no separate code; the identifier is the **Referrer user**'s **Handle**.

**Referral link**:
A link naming a **Referrer user** by their **Handle**, followed before registration so that the registration records a **Referral**; the **Handle**, not a separate code, is the identifier.
_Avoid_: Referral code, invitation

**Referral point value**:
The current value, in **Referral points**, of a single **Referral**: it starts at 10 and, once enough **ReferralPointVote**s are cast, follows their rounded average, always held between 10 and 20.
_Avoid_: Fixed referral bonus, point price

**ReferralPointVote**:
A **Registered user's** vote for the current **Referral point value**.
_Avoid_: Vote unqualified, points vote

**Referral points**:
Points a **Referrer user** earns for each **Referral**, derived from the Referral count and the current **Referral point value** rather than stored.
_Avoid_: Stored points, balance history

**Earned points**:
A **Referrer user**'s total **Referral points**: their Referral count multiplied by the current **Referral point value**, recomputed whenever that value changes rather than stored.
_Avoid_: Referral count unqualified, stored points

**Points balance**:
The points a **Registered user** can still commit to a **CandidateVote** in the current **Election**: their **Base points** and **Earned points**, falling to zero while a counted **CandidateVote** holds them all.
_Avoid_: **Reputation**, **Earned points** unqualified

**Base points**:
Five points a **Registered user** receives on completing registration, in addition to their **Referral points**.
_Avoid_: Starting balance


### Territory and elections

**Territory**:
A territorial unit a person belongs to by where they live, or a **Proposal** is scoped to: the Country, a **Voivodeship**, a **TERC District**, a **Commune**, or a **City**.
_Avoid_: Unit (portal UI label only), District unqualified, **ElectoralDistrict** (elections only)

**Voivodeship** (PL: _Województwo_):
A **Territory** level between the Country and a **TERC District**.
_Avoid_: Province (in this platform), District unqualified

**TERC District** (PL: _Powiat_):
A **Territory** level between a **Voivodeship** and a **Commune**; a person's **Territory** at this level derives their **ElectoralDistrict**.
_Avoid_: District unqualified, **ElectoralDistrict**

**Commune** (PL: _Gmina_):
A **Territory** level between a **TERC District** and a **City**.
_Avoid_: Municipality unqualified

**City** (PL UI label: _Miejscowość_):
The finest **Territory** level, below a **Commune**: an independent locality in SIMC, the official register of localities — one that is not part of another locality, of a residential kind such as a town, village, or settlement. A part of another locality is not a **City** level. The Polish UI label _Miejscowość_ is a translation only; in code and the API the level is always **City**, even though most **City** units are villages, not towns.
_Avoid_: Locality as a separate level, part of a locality as a level, **Commune** called a city by its type label

**ElectoralDistrict**:
One of the 41 electoral districts a **Candidate** stands in, used for elections only — never for scoping a **Proposal**; a person's **ElectoralDistrict** is derived from their **TERC District**. The portal's Polish UI label is _Okręg wyborczy_, a translation only — not the original 1Polska site's Constituency, which could also scope a Postulate or Representative.
_Avoid_: District unqualified, Constituency (original-site term, not equivalent)

**Election**:
A separately configured national election, such as the 2027 parliamentary elections; a **Candidate** profile and the **CandidateVote**s for it belong to one **Election**.
_Avoid_: **ElectoralDistrict** (a district within an **Election**)

**Ended election**:
An **Election** whose end has passed: it is frozen, its **Candidate** profiles are no longer current, and its votes are kept for history but no longer commit **Points balance** in a current **Election**.
_Avoid_: Current election, past election unqualified

**Address change**:
A **Registered user**'s move to a different **Territory**; a move that changes **ElectoralDistrict** is the kind that is counted and increasingly delayed.
_Avoid_: Relocation, address edit

**Browsing scope**:
The **Territory** level or **ElectoralDistrict** currently being viewed — by default the viewer's own chain and district, optionally a specific Territory, the same level anywhere, or everything. It decides what lists and searches show by default; it never changes a **Registered user**'s home **Territory** and grants no voting eligibility.
_Avoid_: Territory switch (implies moving home), **Address change**

**Territory chat** (PL: _Czat jednostki_):
A chat room for a **Territory** — **Voivodeship**, **TERC District**, **Commune**, or **City** — or for an **ElectoralDistrict**: anyone may read, but only a **Registered user** of that **Territory** or **ElectoralDistrict** may post, **Admin**s excepted.
_Avoid_: Unit chat (portal UI label only), **Browsing scope** (viewing a room grants no posting right)


### Proposals

**Proposal** (PL: _Postulat_):
A civic proposal (title and description) scoped to a **Territory**, either always open or open until its end date, that **Registered users** belonging to that **Territory** can vote on, one account per vote.
A **Registered user** may create a **Proposal** only once their account is at least 24 hours old, at most a daily number scaled by **Reputation**, with a title unique within its **Territory** scope; its author is not displayed. When an **Admin** or the system creates a **Proposal**, it has no author. The Polish label _Postulat_ is a translation only — not the original 1Polska site's Postulate, whose creation, scope, and voting rules differ.
_Avoid_: Demand (the former name), Petition, Initiative, Postulate (original-site term, not equivalent)

**Tag**:
A short label on a **Proposal** or **Candidate**, from one shared vocabulary across both, used to group them and filter lists by it.
_Avoid_: Category, topic unqualified

**Perpetual proposal / Dated proposal**:
The two kinds of **Proposal** by how long voting stays open: a _Perpetual proposal_ stays open indefinitely with no end date, while a _Dated proposal_ is open only until its end date, which its creator or a **Moderator** may move.
_Avoid_: Proposal unqualified when the end date matters, expiring proposal

**Pending proposal**:
A **Proposal** that has not yet passed **Proposal approval** for publication, visible only to its creator and eligible approvers in its **Territory**.
_Avoid_: Queued proposal, hidden proposal

**Proposal approval**:
An eligible non-creator **Registered user's** Approve or Disapprove on a **Pending proposal**, weighted by their **Reputation** and distinct from a **ProposalVote** on a **Published proposal**. The **Proposal** becomes a **Published proposal** when creator and approvers together reach the threshold with at least one approver in favour, or alone when a **Moderator** approves their own.
_Avoid_: **ProposalVote**, publishing unqualified

**Published proposal**:
A **Proposal** that has passed **Proposal approval** and is publicly visible.
_Avoid_: Approved proposal unqualified

**Open proposal / Closed proposal**:
Whether voting on a **Published proposal** is currently open: an _Open proposal_ is published, not _Admin-closed_, and — if **Dated** — still before its end date. An **Admin** may close any **Proposal** and reopen it, whatever its kind or dates; that override is independent of publication.
_Avoid_: **Published proposal** unqualified as open, **Pending proposal** as closed

**Soft-delete proposal / Hard-delete proposal**:
The two removals of a **Proposal**: a _Soft-delete proposal_ is hidden reversibly by a **Moderator** or **Admin**, counts for nothing while hidden, and carries no penalty for its creator; a _Hard-delete proposal_ is permanent, **Admin**-only removal of the **Proposal** and its votes and approvals, costing a human creator 10 **Reputation**.
_Avoid_: Delete proposal unqualified, **Erasure**

**ProposalVote**:
The vote a **Registered user** casts on a **Proposal** in scope of their **Territory**, one per account, while that **Proposal** is an **Open proposal**; if the **Registered user** moves out of that scope while it is open, the vote is deleted.
_Avoid_: Vote unqualified


### Candidates and voting

**Candidate** (PL: _Kandydat_):
A person who can be voted for, standing in the **ElectoralDistrict** derived from their **Territory** in one **Election**; a Candidate profile is created by a **Registered user** for themselves, at most one per **Registered user** per **Election**. The Polish label _Kandydat_ is a translation only — not the original 1Polska site's Representative, whose voting and creation rules differ.
_Avoid_: Representative (the former name; also the original-site term, not equivalent), Reprezentant (original-site Polish term, not equivalent)

**CandidateVote**:
A **Registered user's** committed vote of all their points — **Base points** and **Referral points** — to a single **Candidate** in their own **ElectoralDistrict**. The public aggregates of such votes are **Candidate support**, not the vote itself.
_Avoid_: Vote unqualified, RepresentativeVote (the former name)

**Candidate support**:
The public aggregates of the **CandidateVote**s for a **Candidate**: how many voters support them, the total points committed, your own contribution, and its **Public voters**. A **Withdrawn candidate** reports none, because their votes are uncounted.
_Avoid_: **CandidateVote** (a single voter's act), support unqualified

**Candidate sentiment vote**:
An informational Like or Dislike recorded by a **Registered user** on a **Candidate**, optionally with a **Sentiment note**, separate from the **CandidateVote** and moving no points. The vote itself is always private and appears only in aggregates; its note, if present, is public without author attribution — only an **Admin** can see the author.
_Avoid_: Vote unqualified, **CandidateVote**, trust vote

**Sentiment note**:
The optional text, at most 2,000 characters, attached to a **Candidate sentiment vote** and published with only its Like or Dislike — no author, **Handle**, or timestamp. Only an **Admin** sees the author, and **Admin** moderation of the note costs its author **Reputation**.
_Avoid_: Private note, comment unqualified

**Withdrawn candidate / Released vote**:
A _Withdrawn candidate_ is a **Candidate** withdrawn or deleted before the **Election** ends: hidden from candidacy lists, while its **CandidateVote**s are retained but uncounted. Each such vote is a _Released vote_ — its **Points balance** is available again for another **Candidate** in the same **Election** — and reactivating the candidacy makes the votes count again.
_Avoid_: Closed candidacy, revoked vote, deleted vote

**Released-vote email**:
An email to each **Registered user** whose **CandidateVote** became a **Released vote** because their **Candidate** was withdrawn or deleted, notifying them their vote is released.
_Avoid_: Voter notification, voter unqualified

**Public voters**:
The **Registered users** whose vote is shown publicly attributed to them — those who chose public **Vote visibility** — and who are therefore named in public voter lists. Private voters appear only in aggregates and are never named here.
_Avoid_: Voters unqualified, all voters

**Vote visibility**:
Whether a **Registered user's** **ProposalVote** or **CandidateVote** is shown publicly attributed to them, or only counted in aggregates. The voter chooses per vote, defaulting to their setting for that kind of vote; a **Candidate sentiment vote** is always private and aggregate-only, never a visibility choice.
_Avoid_: Public vote / private vote unqualified (say whose choice and which default applies)


### Privacy and data

**Data controller** (PL: _Administrator danych_):
The party deciding the purposes and means of processing **Registered users**' personal data, named in the privacy policy with a contact address for data-protection matters.
_Avoid_: **Admin** (a platform role, not the controller role), operator

**Document acceptance**:
A **Registered user**'s recorded acceptance of a specific version of the terms and privacy policy, captured at registration; for changes notified by email.
_Avoid_: Consent

**Data export**:
A **Registered user's** downloadable copy of their own account and **Civic profile**, candidacies, and votes cast, confirmed with their password.
_Avoid_: Full backup, all my data unqualified

**Erasure** (PL: _Prawo do zapomnienia_):
The fulfilment of a **Registered user**'s request to be forgotten: after the **Grace period**, their identifying personal data is removed, their **Candidate** profile disappears entirely, and content that remains is no longer attributable to them. Erasure is not the same as deactivation.
_Avoid_: Delete account, account removal (say erasure when the forgetting is complete)

**Grace period** (PL: _Okres karencji_):
The 30 days between a **Registered user** requesting erasure and its completion, during which the account is inactive, its public profile is hidden, and signing in again cancels the request.
_Avoid_: Cooling-off, cancellation period

**Erased user** (PL: _Usunięty użytkownik_):
The unattributable remainder left after an **Erasure**: one per erased **Registered user**. Content attributed to an **Erased user** cannot be traced back to the person.
_Avoid_: User 0, anonymous account, tombstone


### Localization

**Supported culture**:
A polish `pl-PL` culture tag is default. All messages with no translation into that culture falls back to English.
_Avoid_: translated language, available language
