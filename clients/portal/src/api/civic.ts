import { apiFetch } from "@/lib/api-client";
import { tokenStore } from "@/auth/token-store";
import type { PagedResponse } from "@/api/types";

/**
 * Public reads that personalise their payload when the visitor is signed in
 * (`canPost`, `myContribution`). `apiFetch` without `skipAuth` throws a
 * client-side 401 when no token is stored, so anonymous visitors must opt out
 * explicitly; signed-in visitors keep the token (and the refresh-on-401 path).
 */
function optionalAuth(): { skipAuth?: boolean } {
  return tokenStore.getAccessToken() ? {} : { skipAuth: true };
}

// ---------------------------------------------------------------------------
// Electoral districts (the 41 okręgi wyborcze)
// ---------------------------------------------------------------------------

export type ElectoralDistrictDto = {
  id: string;
  number: number;
  code: string;
  name: string;
  seatCity?: string | null;
  representativeCount: number;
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

// ---------------------------------------------------------------------------
// Candidate profiles
// ---------------------------------------------------------------------------

export type RepresentativeDto = {
  id: string;
  fullName: string;
  electoralDistrictId: string;
  electoralDistrictNumber: number;
  electoralDistrictName: string;
  party?: string | null;
  bio?: string | null;
  photoUrl?: string | null;
  email?: string | null;
  isActive: boolean;
  createdAtUtc: string;
};

export type RepresentativeSearch = {
  search?: string;
  electoralDistrictId?: string;
  pageNumber?: number;
  pageSize?: number;
  sortBy?: string;
  sortDir?: string;
};

/** Candidate search. Public. */
export async function searchRepresentatives(
  params: RepresentativeSearch = {},
): Promise<PagedResponse<RepresentativeDto>> {
  const qs = new URLSearchParams();
  if (params.search) qs.set("search", params.search);
  if (params.electoralDistrictId) qs.set("electoralDistrictId", params.electoralDistrictId);
  qs.set("pageNumber", String(params.pageNumber ?? 1));
  qs.set("pageSize", String(params.pageSize ?? 20));
  if (params.sortBy) qs.set("sortBy", params.sortBy);
  if (params.sortDir) qs.set("sortDir", params.sortDir);
  return apiFetch<PagedResponse<RepresentativeDto>>(`/api/v1/civic/representatives?${qs}`, {
    skipAuth: true,
  });
}

/** One candidate profile. Public. */
export async function getRepresentative(id: string): Promise<RepresentativeDto> {
  return apiFetch<RepresentativeDto>(`/api/v1/civic/representatives/${encodeURIComponent(id)}`, {
    skipAuth: true,
  });
}

// ---------------------------------------------------------------------------
// Proposals
// ---------------------------------------------------------------------------

export type ProposalDto = {
  id: string;
  title: string;
  description: string;
  isOpen: boolean;
  voteCount: number;
  hasVoted: boolean;
  createdAtUtc: string;
};

export type ProposalVoteResult = {
  voteCount: number;
  hasVoted: boolean;
};

export type ProposalSearch = {
  search?: string;
  pageNumber?: number;
  pageSize?: number;
  sortBy?: string;
  sortDir?: string;
};

/** Proposal listing. Public - voting still requires a session. */
export async function searchProposals(
  params: ProposalSearch = {},
): Promise<PagedResponse<ProposalDto>> {
  const qs = new URLSearchParams();
  if (params.search) qs.set("search", params.search);
  qs.set("pageNumber", String(params.pageNumber ?? 1));
  qs.set("pageSize", String(params.pageSize ?? 20));
  if (params.sortBy) qs.set("sortBy", params.sortBy);
  if (params.sortDir) qs.set("sortDir", params.sortDir);
  return apiFetch<PagedResponse<ProposalDto>>(`/api/v1/civic/proposals?${qs}`, optionalAuth());
}

/** One proposal. Public. */
export async function getProposal(id: string): Promise<ProposalDto> {
  return apiFetch<ProposalDto>(`/api/v1/civic/proposals/${encodeURIComponent(id)}`, optionalAuth());
}

/** Cast or withdraw the caller's vote. Requires a session. */
export async function setProposalVote(id: string, voted: boolean): Promise<ProposalVoteResult> {
  return apiFetch<ProposalVoteResult>(`/api/v1/civic/proposals/${encodeURIComponent(id)}/vote`, {
    method: "POST",
    body: JSON.stringify({ voted }),
  });
}

// ---------------------------------------------------------------------------
// TERC territories. Voivodeships and powiats are hardcoded in src/data/terc.ts;
// the communes are the only level fetched from the API.
// ---------------------------------------------------------------------------

export type CommuneDto = {
  code: number;
  districtCode: number;
  name: string;
  /** TERC type: 1 urban, 2 rural, 3 urban-rural, 4 city in urban-rural. */
  type: number;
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
  electoralDistrictId?: string | null;
};

/** Step 1: create the account and start a registration. Public. */
export async function startRegistration(input: {
  email: string;
  password: string;
  confirmPassword: string;
  phoneNumber?: string | null;
  referralUsernames?: string[] | null;
}): Promise<RegistrationStartedDto> {
  return apiFetch<RegistrationStartedDto>("/api/v1/civic/registration/step1", {
    method: "POST",
    skipAuth: true,
    body: JSON.stringify(input),
  });
}

/** Step 2: store the chosen TERC unit. Needs the step-1 JWT + token. */
export async function setRegistrationTerritory(
  registrationToken: string,
  input: { voivodeshipCode: number; districtCode: number; communeCode: number },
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

// ---------------------------------------------------------------------------
// Unit chats (in-memory on the server)
// ---------------------------------------------------------------------------

export type ChatRoomKind = "voivodeship" | "district" | "commune" | "electoral";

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
// Points, referral votes and representative votes
// ---------------------------------------------------------------------------

export type MyPointsDto = {
  balance: number;
  referralCount: number;
  referralPointValue: number;
  referralVoteCount: number;
  myReferralVote?: number | null;
  representativeId?: string | null;
  representativeName?: string | null;
};

export type RepresentativeSupportDto = {
  representativeId: string;
  representativeName: string;
  voterCount: number;
  totalPoints: number;
  myContribution: number;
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

/** Spend the whole balance on one representative. */
export async function castRepresentativeVote(representativeId: string): Promise<MyPointsDto> {
  return apiFetch<MyPointsDto>("/api/v1/civic/points/representative-vote", {
    method: "PUT",
    body: JSON.stringify({ representativeId }),
  });
}

/** Withdraw the representative vote and free the balance. */
export async function withdrawRepresentativeVote(): Promise<MyPointsDto> {
  return apiFetch<MyPointsDto>("/api/v1/civic/points/representative-vote", { method: "DELETE" });
}

/**
 * Public support totals for one representative. Sent with the token when
 * present so `myContribution` reflects the viewer's own committed points.
 */
export async function getRepresentativeSupport(
  representativeId: string,
): Promise<RepresentativeSupportDto> {
  return apiFetch<RepresentativeSupportDto>(
    `/api/v1/civic/points/representatives/${encodeURIComponent(representativeId)}`,
    optionalAuth(),
  );
}
