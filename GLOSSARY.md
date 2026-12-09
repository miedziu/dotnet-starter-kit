# Civic Platform

The 1Polska civic platform: territorial units, electoral districts, representatives, proposals and voting, and three-step registration with referral points.

## Language

**Referrer user**:
A signed-in user whose referral link was used by a **New referred user** when registering.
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

**Duplicate account**:
An additional account created by the same person as an existing account.
_Avoid_: Second account, alt account

**Proposal**:
A published civic proposal (title and description) that signed-in users can vote on, one account per vote; voting can be closed and reopened.
_Avoid_: Demand (the former name), Petition, Initiative
