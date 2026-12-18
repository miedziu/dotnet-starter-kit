import { Link, useSearchParams } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, Building2, MessageSquare } from "lucide-react";
import { listCommunes, type CommuneDto } from "@/api/civic";
import { VOIVODESHIPS, districtName, districtsOf, voivodeshipName } from "@/data/terc";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { t, type StringKey } from "@/locales/pl";

function typeKey(type: number): StringKey {
  switch (type) {
    case 1:
      return "civic.units.typeUrban";
    case 2:
      return "civic.units.typeRural";
    case 3:
      return "civic.units.typeUrbanRural";
    case 4:
      return "civic.units.typeCity";
    case 5:
      return "civic.units.typeRuralArea";
    case 8:
      return "civic.units.typeDistrict";
    case 9:
      return "civic.units.typeDelegatura";
    default:
      return "civic.units.typeOther";
  }
}

export function UnitsPage() {
  const [params, setParams] = useSearchParams();

  const wojParam = Number(params.get("woj") ?? "");
  const powiatParam = Number(params.get("powiat") ?? "");

  const voivodeshipLabel = voivodeshipName(wojParam);
  const powiatLabel = districtName(powiatParam);
  const powiaty = voivodeshipLabel ? districtsOf(wojParam) : [];

  const communes = useQuery({
    queryKey: ["civic", "communes", powiatParam],
    queryFn: () => listCommunes(powiatParam),
    enabled: Boolean(powiatLabel),
    staleTime: 30 * 60_000,
  });

  const update = (next: Record<string, string | null>) => {
    const merged = new URLSearchParams(params);
    for (const [key, value] of Object.entries(next)) {
      if (value) merged.set(key, value);
      else merged.delete(key);
    }
    setParams(merged, { replace: true });
  };

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-12 md:px-6">
      <header className="max-w-2xl">
        <h1 className="font-display text-3xl font-semibold tracking-tight">{t("civic.units.title")}</h1>
        <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">{t("civic.units.subtitle")}</p>
      </header>

      <div className="mt-6 grid gap-3 sm:grid-cols-2">
        <label className="block">
          <span className="mb-1.5 block text-xs font-semibold uppercase tracking-wider text-[var(--color-muted-foreground)]">
            {t("civic.units.voivodeship")}
          </span>
          <select
            value={wojParam || ""}
            onChange={(e) =>
              update({ woj: e.target.value || null, powiat: null })
            }
            className="h-10 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm"
          >
            <option value="">{t("civic.units.chooseVoivodeship")}</option>
            {VOIVODESHIPS.map((v) => (
              <option key={v.code} value={v.code}>
                {v.name}
              </option>
            ))}
          </select>
        </label>

        <label className="block">
          <span className="mb-1.5 block text-xs font-semibold uppercase tracking-wider text-[var(--color-muted-foreground)]">
            {t("civic.units.district")}
          </span>
          <select
            value={powiatParam || ""}
            onChange={(e) => update({ powiat: e.target.value || null })}
            disabled={!voivodeshipLabel}
            className="h-10 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm disabled:opacity-60"
          >
            <option value="">{t("civic.units.chooseDistrict")}</option>
            {powiaty.map((d) => (
              <option key={d.code} value={d.code}>
                {d.name}
              </option>
            ))}
          </select>
        </label>
      </div>

      {voivodeshipLabel ? (
        <div className="mt-6 flex flex-wrap gap-2">
          <Button asChild variant="outline" size="sm">
            <Link to={`/rejony/wojewodztwo/${wojParam}`}>
              <MessageSquare className="size-4" aria-hidden />
              {t("civic.units.openVoivodeshipChat", { name: voivodeshipLabel })}
            </Link>
          </Button>
          {powiatLabel ? (
            <Button asChild variant="outline" size="sm">
              <Link to={`/rejony/powiat/${powiatParam}`}>
                <MessageSquare className="size-4" aria-hidden />
                {t("civic.units.openDistrictChat", { name: powiatLabel })}
              </Link>
            </Button>
          ) : null}
        </div>
      ) : null}

      <section className="mt-8">
        <h2 className="font-display text-lg font-semibold tracking-tight">{t("civic.units.communes")}</h2>
        <p className="mt-1 text-sm text-[var(--color-muted-foreground)]">{t("civic.units.communesHint")}</p>

        <div className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {!powiatLabel ? (
            <p className="text-sm text-[var(--color-muted-foreground)]">{t("civic.units.pickDistrict")}</p>
          ) : communes.isLoading ? (
            Array.from({ length: 6 }).map((_, i) => <Skeleton key={i} className="h-20 rounded-xl" />)
          ) : communes.data?.length ? (
            communes.data.map((c) => <CommuneCard key={c.code} commune={c} />)
          ) : (
            <p className="text-sm text-[var(--color-muted-foreground)]">{t("civic.units.noCommunes")}</p>
          )}
        </div>
      </section>
    </div>
  );
}

function CommuneCard({ commune }: { commune: CommuneDto }) {
  return (
    <Link to={`/rejony/gmina/${commune.code}`} className="group">
      <Card className="h-full transition-colors group-hover:border-[var(--color-primary)]">
        <CardContent className="flex h-full flex-col p-4">
          <p className="flex items-center gap-2 font-medium">
            <Building2 className="size-4 text-[var(--color-muted-foreground)]" aria-hidden />
            {commune.name}
          </p>
          <p className="mt-1 text-xs text-[var(--color-muted-foreground)]">
            {t(typeKey(commune.type))}
          </p>
          <span className="mt-auto inline-flex items-center gap-1 pt-3 text-xs font-medium text-[var(--color-primary)]">
            {t("civic.units.openChat")}
            <ArrowRight className="size-3.5" aria-hidden />
          </span>
        </CardContent>
      </Card>
    </Link>
  );
}
