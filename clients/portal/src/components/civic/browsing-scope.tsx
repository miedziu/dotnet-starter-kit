import { useQuery } from "@tanstack/react-query";
import { ChevronRight } from "lucide-react";
import { useAuth } from "@/auth/use-auth";
import {
  getCity,
  getCommune,
  getElectoralDistrict,
  getMyCivicProfile,
} from "@/api/civic";
import { districtName, voivodeshipName } from "@/data/terc";
import { cn } from "@/lib/cn";
import { t } from "@/locales/pl";

/** Browsing-scope selection shared by list pages (never an address change). */
export type BrowsingScope =
  | { mode: "mine" }
  | { mode: "all" }
  | { mode: "sameLevel"; level: string }
  | { mode: "specific"; level: string; scopeId: number }
  | { mode: "electoral"; electoralDistrictId: string };

/**
 * Territory breadcrumb for the signed-in user's own chain:
 * Polska | Lubuskie | Powiat Zielona Góra | Sulechów (miasto) | Sejm nr …
 * A city segment appears only for multi-city communes (single-city communes
 * hide their only locality and stop at the commune).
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

  const multiCity =
    profile.data?.cityCode != null && (commune.data?.cityCount ?? 0) > 1;

  const city = useQuery({
    queryKey: ["civic", "city", profile.data?.cityCode],
    queryFn: () => getCity(profile.data!.cityCode!),
    enabled: isAuthenticated && multiCity,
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
  const profileVoivodeshipName = voivodeshipName(p?.voivodeshipCode);
  const profileDistrictName = districtName(p?.districtCode);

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

  if (p?.voivodeshipCode && profileVoivodeshipName) {
    segments.push({
      label: profileVoivodeshipName,
      scope: {
        mode: "specific",
        level: "Voivodeship",
        scopeId: p.voivodeshipCode,
      },
      active: scope.mode === "specific" && scope.level === "Voivodeship",
    });
  }
  if (p?.districtCode && profileDistrictName) {
    segments.push({
      label: `Powiat ${profileDistrictName}`,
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
  if (multiCity && p?.cityCode != null && city.data) {
    segments.push({
      label: city.data.name,
      scope: {
        mode: "specific",
        level: "City",
        scopeId: p.cityCode,
      },
      active: scope.mode === "specific" && scope.level === "City",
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
    <nav aria-label={t("civic.scope.ariaLabel")} className="flex flex-wrap items-center gap-1 text-sm">
      <span className="mr-1 text-[var(--color-muted-foreground)]">{t("civic.scope.label")}</span>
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
        <span className="text-xs text-[var(--color-muted-foreground)]">{t("common.list.loading")}</span>
      )}
    </nav>
  );
}
