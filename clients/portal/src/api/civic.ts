import { apiFetch } from "@/lib/api-client";
import { tokenStore } from "@/auth/token-store";
import type { PagedResponse } from "@/api/types";

/**
 * Public reads that personalise their payload when the visitor is signed in
 * (`canPost`, `myContribution`, `hasVoted`). `apiFetch` without `skipAuth`
 * throws a client-side 401 when no token is stored, so anonymous visitors
 * must opt out explicitly; signed-in visitors keep the token (and the
 * refresh-on-401 path).
 */
function optionalAuth(): { skipAuth?: boolean } {
  return tokenStore.getAccessToken() ? {} : { skipAuth: true };
}

// ---------------------------------------------------------------------------
// Electoral districts (the 41 okręgi wyborcze) and countries
// ---------------------------------------------------------------------------

export type ElectoralDistrictDto = {
  id: string;
  number: number;
  code: string;
  name: string;
  seatCity?: string | null;
  candidateCount: number;
};

/** The 41 electoral districts. Public - no auth token needed. */
export async function listElectoralDistricts(search?: string): Promise<ElectoralDistrictDto[]> {
  const qs = search ? `?search=${encodeURIComponent(search)}` : "";
  return apiFetch<ElectoralDistrictDto[]>(`/api/v1/civic/electoral-districts${qs}`, { skipAuth: true });
}

/** One electoral district. Public. */
export async function getElectoralDistrict(id: string): Promise<ElectoralDistrictDto> {
  return apiFetch<ElectoralDistrictDto>(
    `/api/v1/civic/electoral-districts/${encodeURIComponent(id)}`,
    { skipAuth: true },
  );
}

export type CountryDto = { id: number; name: string };

/** Countries (root territory level). Public. */
export async function listCountries(): Promise<CountryDto[]> {
  return apiFetch<CountryDto[]>(`/api/v1/civic/territories/countries`, { skipAuth: true });
}

// ---------------------------------------------------------------------------
// Candidate profiles
// ---------------------------------------------------------------------------

export type CandidateDto = {
  id: string;
  fullName: string;
  electoralDistrictId: string;
  electoralDistrictNumber: number;
  electoralDistrictName: string;
  party?: string | null;
  bio?: string | null;
  bodyMarkdown?: string | null;
  tags?: string[];
  photoUrl?: string | null;
  email?: string | null;
  isActive: boolean;
  electionId: string;
  isMine: boolean;
  isElectionEnded: boolean;
  createdAtUtc: string;
};

export type CandidateSearch = {
  search?: string;
  electoralDistrictId?: string;
  pageNumber?: number;
  pageSize?: number;
  sortBy?: string;
  sortDir?: string;
  tag?: string;
};

/** Candidate search (current election). Public. */
export async function searchCandidates(
  params: CandidateSearch = {},
): Promise<PagedResponse<CandidateDto>> {
  const qs = new URLSearchParams();
  if (params.search) qs.set("search", params.search);
  if (params.electoralDistrictId) qs.set("electoralDistrictId", params.electoralDistrictId);
  qs.set("pageNumber", String(params.pageNumber ?? 1));
  qs.set("pageSize", String(params.pageSize ?? 20));
  if (params.sortBy) qs.set("sortBy", params.sortBy);
  if (params.sortDir) qs.set("sortDir", params.sortDir);
  if (params.tag) qs.set("tag", params.tag);
  return apiFetch<PagedResponse<CandidateDto>>(`/api/v1/civic/candidates?${qs}`, {
    skipAuth: true,
  });
}

/** One candidate profile. Public. */
export async function getCandidate(id: string): Promise<CandidateDto> {
  return apiFetch<CandidateDto>(`/api/v1/civic/candidates/${encodeURIComponent(id)}`, optionalAuth());
}

export type CandidateInput = {
  fullName: string;
  party?: string | null;
  bio?: string | null;
  bodyMarkdown?: string | null;
  tags?: string[] | null;
  photoUrl?: string | null;
  email?: string | null;
  castVoteOnMe?: boolean;
};

/** Create the caller's own candidate profile for the current election. */
export async function createCandidate(input: CandidateInput): Promise<string> {
  return apiFetch<string>("/api/v1/civic/candidates", {
    method: "POST",
    body: JSON.stringify({ ...input, castVoteOnMe: input.castVoteOnMe ?? true }),
  });
}

/** The caller's own candidate profile for the current election, if any. */
export async function getMyCandidate(): Promise<CandidateDto | null> {
  return apiFetch<CandidateDto | null>("/api/v1/civic/candidates/me");
}

/** Update the caller's own candidate profile. */
export async function updateMyCandidate(input: CandidateInput): Promise<CandidateDto> {
  return apiFetch<CandidateDto>("/api/v1/civic/candidates/me", {
    method: "PUT",
    body: JSON.stringify(input),
  });
}

/** Withdraw the caller's candidate profile (votes retained but uncounted). */
export async function withdrawMyCandidate(): Promise<CandidateDto> {
  return apiFetch<CandidateDto>("/api/v1/civic/candidates/me/withdraw", { method: "POST" });
}

/** Reactivate the caller's candidate profile while its election runs. */
export async function reactivateMyCandidate(): Promise<CandidateDto> {
  return apiFetch<CandidateDto>("/api/v1/civic/candidates/me/reactivate", { method: "POST" });
}

/** Delete the caller's candidate profile (hidden; votes retained but uncounted). */
export async function deleteMyCandidate(): Promise<CandidateDto> {
  return apiFetch<CandidateDto>("/api/v1/civic/candidates/me", { method: "DELETE" });
}

// ---------------------------------------------------------------------------
// Proposals
// ---------------------------------------------------------------------------

export type ProposalDto = {
  id: string;
  title: string;
  description: string;
  scopeLevel: string;
  scopeId: number;
  scopeName: string;
  proposalType: string;
  endDateUtc?: string | null;
  isPublished: boolean;
  isOpen: boolean;
  voteCount: number;
  hasVoted: boolean;
  isAuthor: boolean;
  canEdit: boolean;
  canChangeEndDate: boolean;
  canSoftDelete: boolean;
  canHardDelete: boolean;
  canCloseReopen: boolean;
  approvalWeight: number;
  approvalThreshold: number;
  approveCount: number;
  disapproveCount: number;
  createdAtUtc: string;
  bodyMarkdown?: string | null;
  tags?: string[];
  myVoteIsPublic: boolean;
};

export type ProposalVoteResult = {
  voteCount: number;
  hasVoted: boolean;
  isPublic: boolean;
};

export type ProposalPublicVoterDto = {
  userName?: string | null;
};

export type ProposalSearch = {
  search?: string;
  pageNumber?: number;
  pageSize?: number;
  sortBy?: string;
  sortDir?: string;
  scopeLevel?: string;
  scopeId?: number;
  scopeMode?: string;
  tag?: string;
};

/** Published proposal listing. Public - voting still requires a session. */
export async function searchProposals(
  params: ProposalSearch = {},
): Promise<PagedResponse<ProposalDto>> {
  const qs = new URLSearchParams();
  if (params.search) qs.set("search", params.search);
  qs.set("pageNumber", String(params.pageNumber ?? 1));
  qs.set("pageSize", String(params.pageSize ?? 20));
  if (params.sortBy) qs.set("sortBy", params.sortBy);
  if (params.sortDir) qs.set("sortDir", params.sortDir);
  if (params.scopeLevel) qs.set("scopeLevel", params.scopeLevel);
  if (params.scopeId) qs.set("scopeId", String(params.scopeId));
  if (params.scopeMode) qs.set("scopeMode", params.scopeMode);
  if (params.tag) qs.set("tag", params.tag);
  return apiFetch<PagedResponse<ProposalDto>>(`/api/v1/civic/proposals?${qs}`, optionalAuth());
}

/** Pending proposals visible to the caller for approval. */
export async function listPendingProposals(
  pageNumber = 1,
  pageSize = 20,
): Promise<PagedResponse<ProposalDto>> {
  return apiFetch<PagedResponse<ProposalDto>>(
    `/api/v1/civic/proposals/pending?pageNumber=${pageNumber}&pageSize=${pageSize}`,
  );
}

/** One proposal. Public when Published; Pending only for creator/approvers. */
export async function getProposal(id: string): Promise<ProposalDto> {
  return apiFetch<ProposalDto>(`/api/v1/civic/proposals/${encodeURIComponent(id)}`, optionalAuth());
}

export type CreateProposalInput = {
  title: string;
  description: string;
  scopeLevel: string;
  scopeId: number;
  proposalType?: string;
  endDateUtc?: string | null;
  bodyMarkdown?: string | null;
  tags?: string[] | null;
};

/** Create a proposal in a territory scope. */
export async function createProposal(input: CreateProposalInput): Promise<string> {
  return apiFetch<string>("/api/v1/civic/proposals", {
    method: "POST",
    body: JSON.stringify({
      ...input,
      proposalType: input.proposalType ?? "Perpetual",
      endDateUtc: input.endDateUtc ?? null,
    }),
  });
}

/** Edit a proposal's title, description, markdown body, and tags. */
export async function updateProposal(
  id: string,
  input: {
    title: string;
    description: string;
    bodyMarkdown?: string | null;
    tags?: string[] | null;
  },
): Promise<ProposalDto> {
  return apiFetch<ProposalDto>(`/api/v1/civic/proposals/${encodeURIComponent(id)}`, {
    method: "PUT",
    body: JSON.stringify(input),
  });
}

/** Approve or Disapprove a Pending proposal with reputation weight. */
export async function setProposalApproval(id: string, approve: boolean): Promise<ProposalDto> {
  return apiFetch<ProposalDto>(`/api/v1/civic/proposals/${encodeURIComponent(id)}/approval`, {
    method: "POST",
    body: JSON.stringify({ approve }),
  });
}

/** Change a Dated proposal's end date. */
export async function changeProposalEndDate(id: string, endDateUtc: string): Promise<ProposalDto> {
  return apiFetch<ProposalDto>(`/api/v1/civic/proposals/${encodeURIComponent(id)}/end-date`, {
    method: "PUT",
    body: JSON.stringify({ endDateUtc }),
  });
}

/** Admin close/reopen overrides. */
export async function closeProposal(id: string): Promise<ProposalDto> {
  return apiFetch<ProposalDto>(`/api/v1/civic/proposals/${encodeURIComponent(id)}/close`, { method: "POST" });
}
export async function reopenProposal(id: string): Promise<ProposalDto> {
  return apiFetch<ProposalDto>(`/api/v1/civic/proposals/${encodeURIComponent(id)}/reopen`, { method: "POST" });
}

/** Moderator-or-Admin soft-delete (hidden, uncounted, reversible). */
export async function softDeleteProposal(id: string): Promise<ProposalDto> {
  return apiFetch<ProposalDto>(`/api/v1/civic/proposals/${encodeURIComponent(id)}`, { method: "DELETE" });
}

/** Moderator-or-Admin restore of a soft-deleted proposal. */
export async function restoreProposal(id: string): Promise<ProposalDto> {
  return apiFetch<ProposalDto>(`/api/v1/civic/proposals/${encodeURIComponent(id)}/restore`, { method: "POST" });
}

/** Admin hard-delete (purges records, author -10 reputation). */
export async function hardDeleteProposal(id: string): Promise<void> {
  await apiFetch<void>(`/api/v1/civic/proposals/${encodeURIComponent(id)}/hard`, { method: "DELETE" });
}

/** Cast or withdraw the caller's vote. Requires a session. */
export async function setProposalVote(
  id: string,
  voted: boolean,
  isPublic?: boolean,
): Promise<ProposalVoteResult> {
  return apiFetch<ProposalVoteResult>(`/api/v1/civic/proposals/${encodeURIComponent(id)}/vote`, {
    method: "POST",
    body: JSON.stringify(isPublic === undefined ? { voted } : { voted, isPublic }),
  });
}

/** Publicly attributed voters of a published proposal. Public. */
export async function getProposalPublicVoters(
  id: string,
): Promise<ProposalPublicVoterDto[]> {
  return apiFetch<ProposalPublicVoterDto[]>(
    `/api/v1/civic/proposals/${encodeURIComponent(id)}/voters`,
    { skipAuth: true },
  );
}

// ---------------------------------------------------------------------------
// TERC territories. Voivodeships and powiats are hardcoded in src/data/terc.ts;
// the communes are the only level fetched from the API.
// ---------------------------------------------------------------------------

export type CommuneDto = {
  code: number;
  districtCode: number;
  name: string;
  /** TERC type: 1 urban, 2 rural, 3 urban-rural, 4 city, 5 rural area, 8 Warsaw district, 9 delegatura. */
  type: number;
  /** Number of SIMC city-level localities under this commune. */
  cityCount: number;
};

export type CityDto = {
  code: number;
  communeCode: number;
  name: string;
  /** SIMC kind: 1 village, 95 Warsaw district, 96 town, 98 delegatura. */
  kind: number;
};

/** Communes of one TERC powiat. Public. */
export async function listCommunes(districtCode: number): Promise<CommuneDto[]> {
  return apiFetch<CommuneDto[]>(
    `/api/v1/civic/territories/districts/${districtCode}/communes`,
    { skipAuth: true },
  );
}

/** One TERC commune. Public. */
export async function getCommune(code: number): Promise<CommuneDto> {
  return apiFetch<CommuneDto>(`/api/v1/civic/territories/communes/${code}`, { skipAuth: true });
}

/** City-level localities of one TERC commune. Public. */
export async function listCities(communeCode: number): Promise<CityDto[]> {
  return apiFetch<CityDto[]>(
    `/api/v1/civic/territories/communes/${communeCode}/cities`,
    { skipAuth: true },
  );
}

/** One SIMC city-level locality. Public. */
export async function getCity(code: number): Promise<CityDto> {
  return apiFetch<CityDto>(`/api/v1/civic/territories/cities/${code}`, { skipAuth: true });
}

// ---------------------------------------------------------------------------
// Registration (three steps) and civic profile
// ---------------------------------------------------------------------------

export type RegistrationStartedDto = {
  userId: string;
  registrationToken: string;
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAt: string;
  refreshTokenExpiresAt: string;
};

export type CivicProfileDto = {
  userId: string;
  userName?: string | null;
  displayName?: string | null;
  firstName?: string | null;
  lastName?: string | null;
  isRegistrationComplete: boolean;
  voivodeshipCode?: number | null;
  districtCode?: number | null;
  communeCode?: number | null;
  cityCode?: number | null;
  electoralDistrictId?: string | null;
  reputation: number;
  addressChangeCount: number;
  lastAddressChangeDateUtc?: string | null;
  addressChangeBlockedUntilUtc?: string | null;
  nextProposalAllowedAtUtc?: string | null;
  proposalVotesPublicByDefault: boolean;
  candidateVotesPublicByDefault: boolean;
  deletionRequestedAtUtc?: string | null;
};

export type MyDataExportDto = {
  exportedAtUtc: string;
  userId: string;
  email?: string | null;
  profile: CivicProfileDto;
  candidates: {
    id: string;
    fullName: string;
    electionId: string;
    electoralDistrictId: string;
    isActive: boolean;
    createdAtUtc: string;
  }[];
  proposalVotes: {
    proposalId: string;
    proposalTitle?: string | null;
    isPublic: boolean;
    createdAtUtc: string;
  }[];
  candidateVotes: {
    electionId: string;
    candidateId: string;
    candidateFullName?: string | null;
    isPublic: boolean;
    createdAtUtc: string;
  }[];
};

/** Step 1: create the account and start a registration. Public. */
export async function startRegistration(input: {
  email: string;
  password: string;
  confirmPassword: string;
  phoneNumber?: string | null;
  referralUsernames?: string[] | null;
  requiredName?: string | null;
  termsAndPrivacyAccepted: boolean;
}): Promise<RegistrationStartedDto> {
  return apiFetch<RegistrationStartedDto>("/api/v1/civic/registration/step1", {
    method: "POST",
    skipAuth: true,
    body: JSON.stringify(input),
  });
}

export type ExternalRegistrationStartedDto = {
  registrationToken: string;
};

/** External-auth step 1: start Civic registration for an already signed-in user. */
export async function startExternalRegistration(input: {
  termsAndPrivacyAccepted: boolean;
}): Promise<ExternalRegistrationStartedDto> {
  return apiFetch<ExternalRegistrationStartedDto>("/api/v1/civic/registration/external-start", {
    method: "POST",
    body: JSON.stringify(input),
  });
}

/** Step 2: store the chosen territory (commune and city are optional). Needs the step-1 JWT + token. */
export async function setRegistrationTerritory(
  registrationToken: string,
  input: {
    voivodeshipCode: number;
    districtCode: number;
    communeCode?: number | null;
    cityCode?: number | null;
  },
): Promise<CivicProfileDto> {
  return apiFetch<CivicProfileDto>("/api/v1/civic/registration/step2", {
    method: "PUT",
    headers: { "X-Registration-Token": registrationToken },
    body: JSON.stringify(input),
  });
}

/** Step 3: store the username/names and finish. Needs the step-1 JWT + token. */
export async function completeRegistration(
  registrationToken: string,
  input: { userName: string; firstName: string; lastName: string; phoneNumber?: string | null },
): Promise<CivicProfileDto> {
  return apiFetch<CivicProfileDto>("/api/v1/civic/registration/step3", {
    method: "PUT",
    headers: { "X-Registration-Token": registrationToken },
    body: JSON.stringify(input),
  });
}

/** The signed-in user's civic profile. */
export async function getMyCivicProfile(): Promise<CivicProfileDto> {
  return apiFetch<CivicProfileDto>("/api/v1/civic/profile/me");
}

export type PublicProposalVoteDto = {
  proposalId: string;
  title: string;
  scopeLevel: string;
  createdAtUtc: string;
};

export type PublicCandidateVoteDto = {
  candidateId: string;
  candidateName: string;
  electionId: string;
  points: number;
  isCounted: boolean;
  createdAtUtc: string;
};

/** Public profile of a Registered user, by handle. Private votes appear only as counts. */
export type PublicUserProfileDto = {
  userName: string;
  displayName?: string | null;
  createdAtUtc: string;
  registrationCompletedAtUtc?: string | null;
  reputation: number;
  isModerator: boolean;
  voivodeshipName?: string | null;
  districtName?: string | null;
  communeName?: string | null;
  electoralDistrictName?: string | null;
  electoralDistrictCode?: string | null;
  candidateId?: string | null;
  candidateName?: string | null;
  proposalVotesTotal: number;
  proposalVotesPublic: number;
  proposalVotesPrivate: number;
  candidateVotesTotal: number;
  candidateVotesPublic: number;
  candidateVotesPrivate: number;
  sentimentLikes: number;
  sentimentDislikes: number;
  proposalVotes?: PublicProposalVoteDto[];
  candidateVotes?: PublicCandidateVoteDto[];
};

/** Public user profile by handle. Public — browsing needs no session. */
export async function getPublicUserProfile(userName: string): Promise<PublicUserProfileDto> {
  return apiFetch<PublicUserProfileDto>(
    `/api/v1/civic/users/${encodeURIComponent(userName)}`,
    { skipAuth: true },
  );
}

/** Change the Registered user's territory (district moves are throttled). */
export async function changeMyTerritory(input: {
  voivodeshipCode: number;
  districtCode: number;
  communeCode?: number | null;
  cityCode?: number | null;
}): Promise<CivicProfileDto> {
  return apiFetch<CivicProfileDto>("/api/v1/civic/profile/territory", {
    method: "PUT",
    body: JSON.stringify(input),
  });
}

/** Set the caller's per-type vote-visibility defaults (future votes only). */
export async function setVoteVisibilityDefaults(input: {
  proposalVotesPublicByDefault: boolean;
  candidateVotesPublicByDefault: boolean;
}): Promise<CivicProfileDto> {
  return apiFetch<CivicProfileDto>("/api/v1/civic/profile/vote-visibility", {
    method: "PUT",
    body: JSON.stringify(input),
  });
}

/** Export the signed-in user's own data (minimal scope, password step-up). */
export async function exportMyData(password: string): Promise<MyDataExportDto> {
  return apiFetch<MyDataExportDto>("/api/v1/civic/profile/me/export-data", {
    method: "POST",
    body: JSON.stringify({ password }),
  });
}

/** Request erasure of the signed-in user's account (30-day grace period). */
export async function requestAccountErasure(input: {
  password: string;
  confirmDeletion: boolean;
  confirmVotesDeleted: boolean;
  confirmIrreversible: boolean;
}): Promise<CivicProfileDto> {
  return apiFetch<CivicProfileDto>("/api/v1/civic/profile/me/erasure-request", {
    method: "POST",
    body: JSON.stringify(input),
  });
}

/** Cancel a pending erasure request during the grace period. */
export async function cancelAccountErasure(): Promise<CivicProfileDto> {
  return apiFetch<CivicProfileDto>("/api/v1/civic/profile/me/erasure-cancel", {
    method: "POST",
  });
}

/** Admin-only: set a user's reputation to an absolute value in [-128, 127]. */
export async function setUserReputation(userId: string, value: number): Promise<CivicProfileDto> {
  return apiFetch<CivicProfileDto>(`/api/v1/civic/users/${encodeURIComponent(userId)}/reputation`, {
    method: "PUT",
    body: JSON.stringify({ value }),
  });
}

// ---------------------------------------------------------------------------
// Unit chats (in-memory on the server)
// ---------------------------------------------------------------------------

export type ChatRoomKind = "voivodeship" | "district" | "commune" | "city" | "electoral";

export type ChatMessageDto = {
  id: string;
  roomKey: string;
  authorId: string;
  authorName: string;
  text: string;
  sentAtUtc: string;
};

export type ChatMessagesDto = {
  roomKey: string;
  roomKind: string;
  roomId: string;
  roomName: string;
  canPost: boolean;
  messages: ChatMessageDto[];
};

export type ChatPostResultDto = {
  accepted: boolean;
  retryAfterSeconds: number;
  message?: ChatMessageDto | null;
};

/**
 * Read a room's last ten messages. Reading is public, but the token is still
 * sent when the visitor is signed in: the response carries `canPost`, which the
 * server can only compute from the caller's profile and role.
 */
export async function getChatMessages(
  kind: ChatRoomKind,
  id: string,
): Promise<ChatMessagesDto> {
  return apiFetch<ChatMessagesDto>(`/api/v1/civic/chat/${kind}/${encodeURIComponent(id)}/messages`, optionalAuth());
}

/** Post a message. Requires a session with chat permission. */
export async function postChatMessage(
  kind: ChatRoomKind,
  id: string,
  text: string,
): Promise<ChatPostResultDto> {
  return apiFetch<ChatPostResultDto>(
    `/api/v1/civic/chat/${kind}/${encodeURIComponent(id)}/messages`,
    { method: "POST", body: JSON.stringify({ text }) },
  );
}

// ---------------------------------------------------------------------------
// Points and referral votes (CandidateVote lives with candidates)
// ---------------------------------------------------------------------------

export type MyPointsDto = {
  balance: number;
  basePoints: number;
  earnedPoints: number;
  referralCount: number;
  referralPointValue: number;
  referralVoteCount: number;
  myReferralVote?: number | null;
  candidateId?: string | null;
  candidateName?: string | null;
  candidateVoteReleased: boolean;
  candidateVoteIsPublic: boolean;
};

export type CandidatePublicVoterDto = {
  userName?: string | null;
  points: number;
};

export type CandidateSupportDto = {
  candidateId: string;
  candidateName: string;
  voterCount: number;
  totalPoints: number;
  myContribution: number;
  publicVoters?: CandidatePublicVoterDto[];
  myVoteIsPublic: boolean;
};

/** Caller's points balance and votes. */
export async function getMyPoints(): Promise<MyPointsDto> {
  return apiFetch<MyPointsDto>("/api/v1/civic/points/me");
}

/** Cast or change the referral-value vote (10-20). */
export async function castReferralValueVote(value: number): Promise<MyPointsDto> {
  return apiFetch<MyPointsDto>("/api/v1/civic/points/referral-vote", {
    method: "PUT",
    body: JSON.stringify({ value }),
  });
}

/** Spend the whole balance on one candidate in the current election. */
export async function castCandidateVote(
  candidateId: string,
  isPublic?: boolean,
): Promise<MyPointsDto> {
  const qs = isPublic === undefined ? "" : `?isPublic=${String(isPublic)}`;
  return apiFetch<MyPointsDto>(
    `/api/v1/civic/candidates/${encodeURIComponent(candidateId)}/vote${qs}`,
    { method: "PUT" },
  );
}

/** Withdraw the candidate vote and free the balance. */
export async function withdrawCandidateVote(): Promise<MyPointsDto> {
  return apiFetch<MyPointsDto>("/api/v1/civic/candidates/me/vote", { method: "DELETE" });
}

/**
 * Public support totals for one candidate. Sent with the token when present
 * so `myContribution` reflects the viewer's own committed points.
 */
export async function getCandidateSupport(
  candidateId: string,
): Promise<CandidateSupportDto> {
  return apiFetch<CandidateSupportDto>(
    `/api/v1/civic/candidates/${encodeURIComponent(candidateId)}/support`,
    optionalAuth(),
  );
}

// ---------------------------------------------------------------------------
// Candidate sentiment (informational Like/Dislike; identity always private)
// ---------------------------------------------------------------------------

export type CandidateSentimentSummaryDto = {
  candidateId: string;
  likeCount: number;
  dislikeCount: number;
  mySentiment: string;
  myNote?: string | null;
};

export type CandidateSentimentNoteDto = {
  sentiment: string;
  note: string;
};

export type AdminCandidateSentimentDto = {
  id: string;
  candidateId: string;
  userName?: string | null;
  displayName?: string | null;
  sentiment: string;
  note?: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
};

/** Aggregate sentiment plus the caller's own. Public read. */
export async function getCandidateSentiment(
  candidateId: string,
): Promise<CandidateSentimentSummaryDto> {
  return apiFetch<CandidateSentimentSummaryDto>(
    `/api/v1/civic/candidates/${encodeURIComponent(candidateId)}/sentiment`,
    optionalAuth(),
  );
}

/** Record or change the caller's sentiment (Like | Dislike) with an optional note. */
export async function castCandidateSentiment(
  candidateId: string,
  sentiment: string,
  note?: string | null,
): Promise<CandidateSentimentSummaryDto> {
  return apiFetch<CandidateSentimentSummaryDto>(
    `/api/v1/civic/candidates/${encodeURIComponent(candidateId)}/sentiment`,
    { method: "POST", body: JSON.stringify({ sentiment, note: note ?? null }) },
  );
}

/** Withdraw the caller's sentiment vote. */
export async function withdrawCandidateSentiment(
  candidateId: string,
): Promise<CandidateSentimentSummaryDto> {
  return apiFetch<CandidateSentimentSummaryDto>(
    `/api/v1/civic/candidates/${encodeURIComponent(candidateId)}/sentiment`,
    { method: "DELETE" },
  );
}

/** Public anonymous sentiment notes (sentiment + text only). Public. */
export async function listCandidateSentimentNotes(
  candidateId: string,
): Promise<CandidateSentimentNoteDto[]> {
  return apiFetch<CandidateSentimentNoteDto[]>(
    `/api/v1/civic/candidates/${encodeURIComponent(candidateId)}/sentiment/notes`,
    { skipAuth: true },
  );
}

/** Admin-only attributed sentiment rows for moderation. */
export async function listAdminCandidateSentiment(
  candidateId: string,
): Promise<AdminCandidateSentimentDto[]> {
  return apiFetch<AdminCandidateSentimentDto[]>(
    `/api/v1/civic/candidates/${encodeURIComponent(candidateId)}/sentiment/admin`,
  );
}

/** Admin-only: replace a sentiment note's text (no reputation penalty). */
export async function updateAdminCandidateSentimentNote(
  sentimentId: string,
  note: string | null,
): Promise<AdminCandidateSentimentDto> {
  return apiFetch<AdminCandidateSentimentDto>(
    `/api/v1/civic/candidate-sentiment/${encodeURIComponent(sentimentId)}/note`,
    { method: "PUT", body: JSON.stringify({ note }) },
  );
}

/** Admin-only: clear a sentiment note for abuse (author −5 reputation, once). */
export async function deleteAdminCandidateSentimentNote(
  sentimentId: string,
): Promise<string> {
  return apiFetch<string>(
    `/api/v1/civic/candidate-sentiment/${encodeURIComponent(sentimentId)}/note`,
    { method: "DELETE" },
  );
}

/** Admin-only: delete a whole sentiment vote for abuse (author −5 reputation, once). */
export async function deleteAdminCandidateSentiment(
  sentimentId: string,
): Promise<string> {
  return apiFetch<string>(
    `/api/v1/civic/candidate-sentiment/${encodeURIComponent(sentimentId)}`,
    { method: "DELETE" },
  );
}
