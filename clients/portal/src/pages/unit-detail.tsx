import { Link, useParams } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { ArrowLeft } from "lucide-react";
import { getCommune } from "@/api/civic";
import { districtName, voivodeshipName } from "@/data/terc";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { UnitChat } from "@/components/civic/unit-chat";
import { t } from "@/locales/pl";

type UnitKind = "voivodeship" | "district" | "commune";

// Polish URL segment -> internal (API) chat kind.
const URL_KINDS: Partial<Record<string, UnitKind>> = {
  wojewodztwo: "voivodeship",
  powiat: "district",
  gmina: "commune",
};

export function UnitDetailPage() {
  const { kind: kindSlug = "", code = "" } = useParams();
  const kind = URL_KINDS[kindSlug];

  const numericCode = Number(code);
  const valid = kind !== undefined && Number.isFinite(numericCode) && numericCode > 0;

  const commune = useQuery({
    queryKey: ["civic", "commune", numericCode],
    queryFn: () => getCommune(numericCode),
    enabled: valid && kind === "commune",
    staleTime: 30 * 60_000,
  });

  if (!valid) {
    return (
      <div className="mx-auto w-full max-w-3xl px-4 py-16 md:px-6">
        <p className="text-sm text-[var(--color-muted-foreground)]">{t("civic.units.notFound")}</p>
        <Button asChild variant="outline" size="sm" className="mt-4">
          <Link to="/rejony">{t("civic.units.back")}</Link>
        </Button>
      </div>
    );
  }

  if (kind === "commune" && commune.isLoading) {
    return (
      <div className="mx-auto w-full max-w-3xl space-y-4 px-4 py-12 md:px-6">
        <Skeleton className="h-8 w-40" />
        <Skeleton className="h-24 rounded-xl" />
        <Skeleton className="h-64 rounded-xl" />
      </div>
    );
  }

  if (kind === "commune" && (commune.isError || !commune.data)) {
    return (
      <div className="mx-auto w-full max-w-3xl px-4 py-16 md:px-6">
        <p className="text-sm text-[var(--color-muted-foreground)]">{t("civic.units.notFound")}</p>
        <Button asChild variant="outline" size="sm" className="mt-4">
          <Link to="/rejony">{t("civic.units.back")}</Link>
        </Button>
      </div>
    );
  }

  let title: string;
  let breadcrumb: string;
  if (kind === "voivodeship") {
    title = voivodeshipName(numericCode) ?? t("civic.units.voivodeshipNamed", { code: numericCode });
    breadcrumb = t("civic.units.voivodeship");
  } else if (kind === "district") {
    const district = districtName(numericCode);
    title = district ?? t("civic.units.districtNamed", { code: numericCode });
    const voivodeshipCode = Math.floor(numericCode / 100);
    breadcrumb = district
      ? `${voivodeshipName(voivodeshipCode) ?? t("civic.units.voivodeshipNamed", { code: voivodeshipCode })} · ${t("civic.units.district")}`
      : t("civic.units.district");
  } else {
    const c = commune.data!;
    title = c.name;
    const communeDistrictName = districtName(c.districtCode);
    const communeVoivodeshipName = communeDistrictName
      ? voivodeshipName(Math.floor(c.districtCode / 100))
      : undefined;
    breadcrumb = `${communeVoivodeshipName ?? t("civic.units.voivodeshipNamed", { code: 0 })} · ${communeDistrictName ?? t("civic.units.districtNamed", { code: c.districtCode })} · ${t("civic.units.commune")}`;
  }

  return (
    <div className="mx-auto w-full max-w-3xl space-y-6 px-4 py-12 md:px-6">
      <Link
        to="/rejony"
        className="inline-flex items-center gap-1.5 text-xs font-medium text-[var(--color-muted-foreground)] hover:text-[var(--color-foreground)]"
      >
        <ArrowLeft className="size-3.5" aria-hidden />
        {t("civic.units.back")}
      </Link>

      <header>
        <p className="text-xs font-semibold uppercase tracking-[0.18em] text-[var(--color-muted-foreground)]">
          {breadcrumb}
        </p>
        <h1 className="mt-1 font-display text-3xl font-semibold tracking-tight">{title}</h1>
        <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">{t("civic.units.chatHint")}</p>
      </header>

      <UnitChat kind={kind} id={String(numericCode)} title={title} />
    </div>
  );
}
