import { useEffect, useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Home, Loader2, ShieldAlert, Star } from "lucide-react";
import { toast } from "sonner";
import {
  changeMyTerritory,
  getCity,
  getCommune,
  getMyCivicProfile,
  setUserReputation,
  type CivicProfileDto,
} from "@/api/civic";
import { useAuth } from "@/auth/use-auth";
import { ApiRequestError } from "@/lib/api-client";
import { districtName, voivodeshipName } from "@/data/terc";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { SettingsSection } from "@/pages/settings/settings-layout";
import {
  TerritoryTripleSelect,
  type TerritoryTriple,
} from "@/components/civic/territory-select";
import { t } from "@/locales/pl";

function message(error: unknown, fallback: string): string {
  if (error instanceof ApiRequestError) {
    return error.problem?.detail ?? error.problem?.title ?? error.message;
  }
  return fallback;
}

function formatCountdown(ms: number): string {
  const totalSeconds = Math.max(0, Math.floor(ms / 1000));
  const days = Math.floor(totalSeconds / 86_400);
  const hours = Math.floor((totalSeconds % 86_400) / 3_600);
  const minutes = Math.floor((totalSeconds % 3_600) / 60);
  const seconds = totalSeconds % 60;
  if (days > 0) return `${days}d ${hours}h ${minutes}m`;
  if (hours > 0) return `${hours}h ${minutes}m ${seconds}s`;
  return `${minutes}m ${seconds}s`;
}

const REPUTATION_MANAGE_PERMISSION = "Permissions.Civic.Users.ManageReputation";

/**
 * Registered-user territory changes with the forever-counted district-move
 * throttle (comboboxes disabled + countdown while blocked), plus reputation
 * display and the Admin reputation setter.
 */
export function AddressChangePanel() {
  const { user } = useAuth();
  const queryClient = useQueryClient();

  const profile = useQuery({
    queryKey: ["civic", "profile", "me"],
    queryFn: getMyCivicProfile,
  });

  const [triple, setTriple] = useState<TerritoryTriple | null>(null);
  const [now, setNow] = useState(() => Date.now());
  const [adminValue, setAdminValue] = useState("");

  const blockedUntil = profile.data?.addressChangeBlockedUntilUtc ?? null;
  const blocked = blockedUntil !== null && new Date(blockedUntil).getTime() > now;

  useEffect(() => {
    if (!blocked) return;
    const timer = setInterval(() => setNow(Date.now()), 1000);
    return () => clearInterval(timer);
  }, [blocked]);

  // Seed the selects from the fetched profile once it lands. Commune and city
  // are optional: a profile may stop at the district.
  const initialTriple = useMemo<TerritoryTriple | null>(() => {
    const p = profile.data;
    if (!p?.voivodeshipCode || !p.districtCode) return null;
    return {
      voivodeshipCode: p.voivodeshipCode,
      districtCode: p.districtCode,
      communeCode: p.communeCode ?? 0,
      cityCode: p.cityCode ?? 0,
    };
  }, [profile.data]);

  const currentCommune = useQuery({
    queryKey: ["civic", "commune", profile.data?.communeCode],
    queryFn: () => getCommune(profile.data!.communeCode!),
    enabled: Boolean(profile.data?.communeCode),
    staleTime: 30 * 60_000,
  });

  const currentCity = useQuery({
    queryKey: ["civic", "city", profile.data?.cityCode],
    queryFn: () => getCity(profile.data!.cityCode!),
    enabled: Boolean(profile.data?.cityCode),
    staleTime: 30 * 60_000,
  });

  const changeTerritory = useMutation({
    mutationFn: (next: TerritoryTriple) =>
      changeMyTerritory({
        voivodeshipCode: next.voivodeshipCode,
        districtCode: next.districtCode,
        communeCode: next.communeCode || null,
        cityCode: next.cityCode || null,
      }),
    onSuccess: () => {
      toast.success(t("civic.address.saved"));
      void queryClient.invalidateQueries({ queryKey: ["civic", "profile"] });
      void queryClient.invalidateQueries({ queryKey: ["civic", "points"] });
      void queryClient.invalidateQueries({ queryKey: ["civic", "candidates"] });
    },
    onError: (e) => toast.error(message(e, t("civic.address.error"))),
  });

  const setReputation = useMutation({
    mutationFn: (value: number) => setUserReputation(user?.id ?? "", value),
    onSuccess: () => {
      toast.success(t("civic.address.reputationSaved"));
      void queryClient.invalidateQueries({ queryKey: ["civic", "profile"] });
    },
    onError: (e) => toast.error(message(e, t("civic.address.reputationError"))),
  });

  const isAdmin = (user?.permissions ?? []).includes(REPUTATION_MANAGE_PERMISSION);
  const selected = triple ?? initialTriple;
  const unchanged =
    selected !== null &&
    initialTriple !== null &&
    selected.voivodeshipCode === initialTriple.voivodeshipCode &&
    selected.districtCode === initialTriple.districtCode &&
    selected.communeCode === initialTriple.communeCode &&
    selected.cityCode === initialTriple.cityCode;
  const complete =
    selected !== null &&
    selected.voivodeshipCode > 0 &&
    selected.districtCode > 0;

  const currentTerritoryName = (p: CivicProfileDto | undefined): string => {
    if (!p?.voivodeshipCode) return "—";
    const voivodeship = voivodeshipName(p.voivodeshipCode) ?? String(p.voivodeshipCode);
    const district = districtName(p.districtCode) ?? String(p.districtCode ?? "");
    const commune = p.communeCode
      ? (currentCommune.data?.name ?? String(p.communeCode))
      : null;
    const city = p.cityCode
      ? (currentCity.data?.name ?? String(p.cityCode))
      : null;
    return [city, commune, district, voivodeship].filter(Boolean).join(", ");
  };

  return (
    <SettingsSection
      title={t("civic.address.title")}
      icon={Home}
      description={t("civic.address.description")}
    >
      <div className="space-y-3">
        <p className="text-sm">
          <span className="text-[var(--color-muted-foreground)]">{t("civic.address.current")}: </span>
          <span className="font-medium">{currentTerritoryName(profile.data)}</span>
        </p>

        <p className="flex items-center gap-1.5 text-xs text-[var(--color-muted-foreground)]">
          <Star className="size-3.5" aria-hidden />
          {t("civic.address.reputation")}:{" "}
          <span className="font-semibold text-[var(--color-foreground)]">
            {profile.data ? profile.data.reputation : "—"}
          </span>
          {profile.data && profile.data.reputation >= 20 ? (
            <span className="rounded-full bg-[var(--color-primary-soft)] px-2 py-0.5 font-medium text-[var(--color-primary)]">
              {t("civic.address.moderator")}
            </span>
          ) : null}
        </p>

        {profile.data?.nextProposalAllowedAtUtc ? (
          <p className="flex items-center gap-1.5 text-xs text-[var(--color-destructive)]">
            <ShieldAlert className="size-3.5" aria-hidden />
            {t("civic.address.proposalDelay", {
              date: new Date(profile.data.nextProposalAllowedAtUtc).toLocaleString(),
            })}
          </p>
        ) : null}

        {blocked && blockedUntil ? (
          <p role="alert" className="rounded-lg border border-[var(--color-border)] bg-[var(--color-muted)] px-3 py-2 text-sm">
            {t("civic.address.blockedUntil", {
              countdown: formatCountdown(new Date(blockedUntil).getTime() - now),
              date: new Date(blockedUntil).toLocaleString(),
            })}
          </p>
        ) : null}

        <TerritoryTripleSelect
          value={
            selected ?? {
              voivodeshipCode: 0,
              districtCode: 0,
              communeCode: 0,
              cityCode: 0,
            }
          }
          onChange={setTriple}
          disabled={blocked || profile.isLoading}
        />

        <div className="flex items-center gap-3">
          <Button
            type="button"
            size="sm"
            disabled={blocked || !complete || unchanged || changeTerritory.isPending}
            onClick={() => selected && changeTerritory.mutate(selected)}
          >
            {changeTerritory.isPending ? <Loader2 className="size-4 animate-spin" aria-hidden /> : null}
            {t("civic.address.changeCta")}
          </Button>
          <p className="text-xs text-[var(--color-muted-foreground)]">
            {t("civic.address.movePolicy", { count: profile.data?.addressChangeCount ?? 0 })}
          </p>
        </div>

        {isAdmin && user ? (
          <div className="border-t border-[var(--color-border)] pt-4">
            <p className="text-sm font-medium">{t("civic.address.adminTitle")}</p>
            <p className="mt-1 text-xs text-[var(--color-muted-foreground)]">
              {t("civic.address.adminBody")}
            </p>
            <div className="mt-3 flex flex-wrap items-center gap-2">
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={setReputation.isPending}
                onClick={() => setReputation.mutate(-127)}
              >
                {t("civic.address.setBot")}
              </Button>
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={setReputation.isPending}
                onClick={() => setReputation.mutate(1)}
              >
                {t("civic.address.setRestore")}
              </Button>
              <Input
                value={adminValue}
                onChange={(e) => setAdminValue(e.target.value.replace(/[^0-9-]/g, ""))}
                placeholder={t("civic.address.reputationPlaceholder")}
                aria-label={t("civic.address.reputationPlaceholder")}
                className="h-9 w-32"
                inputMode="numeric"
              />
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={
                  setReputation.isPending ||
                  adminValue === "" ||
                  Number(adminValue) < -128 ||
                  Number(adminValue) > 127
                }
                onClick={() => setReputation.mutate(Number(adminValue))}
              >
                {t("civic.address.setCustom")}
              </Button>
            </div>
          </div>
        ) : null}
      </div>
    </SettingsSection>
  );
}
