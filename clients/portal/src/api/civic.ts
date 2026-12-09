import { apiFetch } from "@/lib/api-client";
import type { PagedResponse } from "@/api/types";

export type DistrictDto = {
  id: string;
  number: number;
  code: string;
  name: string;
  seatCity?: string | null;
  representativeCount: number;
};

export type RepresentativeDto = {  id: string;
  fullName: string;
  districtId: string;
  districtNumber: number;
  districtName: string;
  party?: string | null;
  bio?: string | null;
  photoUrl?: string | null;
  email?: string | null;
  isActive: boolean;
  createdAtUtc: string;
};

/** The 41 electoral districts. Public - no auth token needed. */
export async function listDistricts(search?: string): Promise<DistrictDto[]> {
  const qs = search ? `?search=${encodeURIComponent(search)}` : "";
  return apiFetch<DistrictDto[]>(`/api/v1/civic/districts${qs}`, { skipAuth: true });
}

/** One district. Public. */
export async function getDistrict(id: string): Promise<DistrictDto> {
  return apiFetch<DistrictDto>(`/api/v1/civic/districts/${encodeURIComponent(id)}`, { skipAuth: true });
}

export type RepresentativeSearch = {
  search?: string;
  districtId?: string;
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
  if (params.districtId) qs.set("districtId", params.districtId);
  qs.set("pageNumber", String(params.pageNumber ?? 1));
  qs.set("pageSize", String(params.pageSize ?? 20));
  if (params.sortBy) qs.set("sortBy", params.sortBy);
  if (params.sortDir) qs.set("sortDir", params.sortDir);
  return apiFetch<PagedResponse<RepresentativeDto>>(`/api/v1/civic/representatives?${qs}`, { skipAuth: true });
}

/** One candidate profile. Public. */
export async function getRepresentative(id: string): Promise<RepresentativeDto> {
  return apiFetch<RepresentativeDto>(`/api/v1/civic/representatives/${encodeURIComponent(id)}`, { skipAuth: true });
}

export type DemandDto = {
  id: string;
  title: string;
  description: string;
  isOpen: boolean;
  voteCount: number;
  hasVoted: boolean;
  createdAtUtc: string;
};

export type DemandVoteResult = {
  voteCount: number;
  hasVoted: boolean;
};

export type DemandSearch = {
  search?: string;
  pageNumber?: number;
  pageSize?: number;
  sortBy?: string;
  sortDir?: string;
};

/** Demand listing. Public - voting still requires a session. */
export async function searchDemands(
  params: DemandSearch = {},
): Promise<PagedResponse<DemandDto>> {
  const qs = new URLSearchParams();
  if (params.search) qs.set("search", params.search);
  qs.set("pageNumber", String(params.pageNumber ?? 1));
  qs.set("pageSize", String(params.pageSize ?? 20));
  if (params.sortBy) qs.set("sortBy", params.sortBy);
  if (params.sortDir) qs.set("sortDir", params.sortDir);
  return apiFetch<PagedResponse<DemandDto>>(`/api/v1/civic/demands?${qs}`, { skipAuth: true });
}

/** One demand. Public. */
export async function getDemand(id: string): Promise<DemandDto> {
  return apiFetch<DemandDto>(`/api/v1/civic/demands/${encodeURIComponent(id)}`, { skipAuth: true });
}

/** Cast or withdraw the caller's vote. Requires a session. */
export async function setDemandVote(id: string, voted: boolean): Promise<DemandVoteResult> {
  return apiFetch<DemandVoteResult>(`/api/v1/civic/demands/${encodeURIComponent(id)}/vote`, {
    method: "POST",
    body: JSON.stringify({ voted }),
  });
}
