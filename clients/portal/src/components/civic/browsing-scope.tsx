import { useQuery } from "@tanstack/react-query";
import { ChevronRight } from "lucide-react";
import { useAuth } from "@/auth/use-auth";
import {
  getCommune,
  getElectoralDistrict,
  getMyCivicProfile,
} from "@/api/civic";
import { VOIVODESHIPS, DISTRICTS } from "@/data/terc";
import { cn } from "@/lib/cn";

/** Browsing-scope selection shared by list pages (never an address change). */
export type BrowsingScope =
  | { mode: "mine" }
  | { mode: "all" }
  | { mode: "sameLevel"; level: string }
  | { mode: "specific"; level: string; scopeId: number }
  | { mode: "electoral"; electoralDistrictId: string };

const LEVEL_LABEL: Record<string, string> = {
  Country: "Polska",
  Voivodeship: "Województwo",
  District: "Powiat",
  Commune: "Gmina",
};

/**
 * Territory breadcrumb for the signed-in user's own chain:
 * Polska | Lubuskie | Powiat Zielona Góra | Sulechów | Sejm nr …
 * Clicking a segment sets the browsing scope for the host list page;
 * it never changes the user's registered Territory (ADR-0005 scope model).
 */
export function BrowsingScopeBar({
  scope,
  onScopeChange,
}: {
  scope: BrowsingScope;
  onScopeChange: (scope: BrowsingScope) => void;
}) {
  const { isAuthenticated } = useAuth();
  const profile = useQuery({
    queryKey: ["civic", "profile", "me"],
    queryFn: getMyCivicProfile,
    enabled: isAuthenticated,
    staleTime: 60_000,
  });

  const commune = useQuery({
    queryKey: ["civic", "commune", profile.data?.communeCode],
    queryFn: () => getCommune(profile.data!.communeCode!),
    enabled: profile.data?.communeCode != null,
    staleTime: 300_000,
  });

  const district = useQuery({
    queryKey: ["civic", "electoral-district", profile.data?.electoralDistrictId],
    queryFn: () =>
      getElectoralDistrict(profile.data!.electoralDistrictId!),
    enabled: profile.data?.electoralDistrictId != null,
    staleTime: 300_000,
  });

  if (!isAuthenticated) {
    return null;
  }

  const p = profile.data;
  const voivodeshipName = p?.voivodeshipCode
    ? VOIVODESHIPS.find((v) => v.code === p.voivodeshipCode)?.name
    : undefined;
  const districtName = p?.districtCode
    ? DISTRICTS.find((d) => d.code === p.districtCode)?.name
    : undefined;

  const segments: {
    label: string;
    scope: BrowsingScope;
    active: boolean;
  }[] = [
    {
      label: "Wszystko",
      scope: { mode: "all" },
      active: scope.mode === "all",
    },
    {
      label: "Polska",
      scope: { mode: "specific", level: "Country", scopeId: 1 },
      active:
        scope.mode === "specific" && scope.level === "Country",
    },
  ];

  if (p?.voivodeshipCode && voivodeshipName) {
    segments.push({
      label: voivodeshipName,
      scope: {
        mode: "specific",
        level: "Voivodeship",
        scopeId: p.voivodeshipCode,
      },
      active: scope.mode === "specific" && scope.level === "Voivodeship",
    });
  }
  if (p?.districtCode && districtName) {
    segments.push({
      label: `Powiat ${districtName}`,
      scope: {
        mode: "specific",
        level: "District",
        scopeId: p.districtCode,
      },
      active: scope.mode === "specific" && scope.level === "District",
    });
  }
  if (p?.communeCode && commune.data) {
    segments.push({
      label: commune.data.name,
      scope: {
        mode: "specific",
        level: "Commune",
        scopeId: p.communeCode,
      },
      active: scope.mode === "specific" && scope.level === "Commune",
    });
  }
  if (p?.electoralDistrictId && district.data) {
    segments.push({
      label: `Sejm nr ${district.data.number}`,
      scope: {
        mode: "electoral",
        electoralDistrictId: p.electoralDistrictId,
      },
      active: scope.mode === "electoral",
    });
  }

  return (
    <nav aria-label="Zakres przeglądania terytorium" className="flex flex-wrap items-center gap-1 text-sm">
      <span className="mr-1 text-[var(--color-muted-foreground)]">Zakres:</span>
      {segments.map((segment, index) => (
        <span key={segment.label} className="flex items-center gap-1">
          {index > 0 && (
            <ChevronRight className="size-3.5 text-[var(--color-muted-foreground)]" aria-hidden />
          )}
          <button
            type="button"
            onClick={() => onScopeChange(segment.scope)}
            aria-current={segment.active ? "true" : undefined}
            className={cn(
              "rounded-md px-2 py-1 font-medium transition-colors",
              segment.active
                ? "bg-[var(--color-primary-soft)] text-[var(--color-primary)]"
                : "text-[var(--color-muted-foreground)] hover:bg-[var(--color-accent)] hover:text-[var(--color-foreground)]",
            )}
          >
            {segment.label}
          </button>
        </span>
      ))}
      {profile.isLoading && (
        <span className="text-xs text-[var(--color-muted-foreground)]">Ładowanie…</span>
      )}
    </nav>
  );
}

/** Human label for a scope level (used by Same-level selectors). */
export function scopeLevelLabel(level: string): string {
  return LEVEL_LABEL[level] ?? level;
}
