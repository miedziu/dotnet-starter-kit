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
When an Admin or the system creates a **Proposal**, it has no author.
_Avoid_: Demand (the former name), Petition, Initiative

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
One of the 41 electoral districts a **Candidate** stands in, used for elections only — never for scoping a **Proposal**; a person's **ElectoralDistrict** is derived from their TERC District.
_Avoid_: District unqualified

**Election**:
A separately configured national election, such as the 2027 parliamentary elections; a **Candidate** profile and the **CandidateVote**s for it belong to one **Election**.
_Avoid_: ElectoralDistrict (a district within an **Election**)

**Registered user**:
A person who has completed registration, belongs to a **Territory**, has a handle, and can vote; being a **Registered user** alone does not make them a **Candidate**.
_Avoid_: Civic user, normal user, citizen, person, user unqualified

**Candidate**:
A person who can be voted for, standing in the **ElectoralDistrict** derived from their **Territory** in one **Election**; a Candidate profile is created by a **Registered user** for themselves, at most one per **Registered user** per **Election**.
_Avoid_: Representative (the former name)

**ProposalVote**:
The vote a **Registered user** casts on a **Proposal** in scope of their **Territory**, one per account, while voting on that **Proposal** is open; if the **Registered user** moves out of that scope while it is open, the vote is deleted.
_Avoid_: Vote unqualified

**ReferralPointVote**:
A **Registered user's** vote for the current value of **Referral points**.
_Avoid_: Vote unqualified, points vote

**CandidateVote**:
A **Registered user's** committed vote of all their points — **Base points** and **Referral points** — to a single **Candidate**.
_Avoid_: Vote unqualified, support, RepresentativeVote (the former name)

**Reputation**:
A **Registered user's** standing score starting at 1, bounded between -128 and 127, gained when their proposal is accepted and lost when a queued proposal of theirs draws many Disapproves; referrals do not affect it, and a bot-like registration starts at -128.
_Avoid_: Referral points, Points balance

**Moderator**:
A **Registered user** with **Reputation** of at least 20, trusted to publish their own proposals alone, edit **Published proposal**s in any **Territory**, and soft-delete proposals.
_Avoid_: Admin (a separate permission)

**Ghost vote**:
An approval or Disapprove recorded on a **Pending proposal** by a **Registered user** with **Reputation** of 0 or less; it is retained but counts as zero.
_Avoid_: Shadow vote, negative vote
