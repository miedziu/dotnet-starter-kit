import { Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, Building2, MessageSquare } from "lucide-react";
import { listCommunes, type CommuneDto } from "@/api/civic";
import { DISTRICTS, districtsOf, type District, type Voivodeship } from "@/data/terc";
import { VOIVODESHIPS } from "@/data/terc";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";

type UnitTypeKey =
  | "units.typeUrban"
  | "units.typeRural"
  | "units.typeUrbanRural"
  | "units.typeCity"
  | "units.typeRuralArea";

function typeKey(type: number): UnitTypeKey {
  switch (type) {
    case 1:
      return "units.typeUrban";
    case 2:
      return "units.typeRural";
    case 3:
      return "units.typeUrbanRural";
    case 4:
      return "units.typeCity";
    default:
      return "units.typeRuralArea";
  }
}

export function UnitsPage() {
  const { t } = useTranslation("civic");
  const [params, setParams] = useSearchParams();

  const wojParam = Number(params.get("woj") ?? "");
  const powiatParam = Number(params.get("powiat") ?? "");

  const voivodeship: Voivodeship | undefined = VOIVODESHIPS.find((v) => v.code === wojParam);
  const powiat: District | undefined = DISTRICTS.find((d) => d.code === powiatParam);
  const powiaty = voivodeship ? districtsOf(voivodeship.code) : [];

  const communes = useQuery({
    queryKey: ["civic", "communes", powiat?.code],
    queryFn: () => listCommunes(powiat!.code),
    enabled: Boolean(powiat),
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
        <h1 className="font-display text-3xl font-semibold tracking-tight">{t("units.title")}</h1>
        <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">{t("units.subtitle")}</p>
      </header>

      <div className="mt-6 grid gap-3 sm:grid-cols-2">
        <label className="block">
          <span className="mb-1.5 block text-[11.5px] font-semibold uppercase tracking-wider text-[var(--color-muted-foreground)]">
            {t("units.voivodeship")}
          </span>
          <select
            value={wojParam || ""}
            onChange={(e) =>
              update({ woj: e.target.value || null, powiat: null })
            }
            className="h-10 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm"
          >
            <option value="">{t("units.chooseVoivodeship")}</option>
            {VOIVODESHIPS.map((v) => (
              <option key={v.code} value={v.code}>
                {v.name}
              </option>
            ))}
          </select>
        </label>

        <label className="block">
          <span className="mb-1.5 block text-[11.5px] font-semibold uppercase tracking-wider text-[var(--color-muted-foreground)]">
            {t("units.district")}
          </span>
          <select
            value={powiatParam || ""}
            onChange={(e) => update({ powiat: e.target.value || null })}
            disabled={!voivodeship}
            className="h-10 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm disabled:opacity-60"
          >
            <option value="">{t("units.chooseDistrict")}</option>
            {powiaty.map((d) => (
              <option key={d.code} value={d.code}>
                {d.name}
              </option>
            ))}
          </select>
        </label>
      </div>

      {voivodeship ? (
        <div className="mt-6 flex flex-wrap gap-2">
          <Button asChild variant="outline" size="sm">
            <Link to={`/units/voivodeship/${voivodeship.code}`}>
              <MessageSquare className="size-4" aria-hidden />
              {t("units.openVoivodeshipChat", { name: voivodeship.name })}
            </Link>
          </Button>
          {powiat ? (
            <Button asChild variant="outline" size="sm">
              <Link to={`/units/district/${powiat.code}`}>
                <MessageSquare className="size-4" aria-hidden />
                {t("units.openDistrictChat", { name: powiat.name })}
              </Link>
            </Button>
          ) : null}
        </div>
      ) : null}

      <section className="mt-8">
        <h2 className="font-display text-lg font-semibold tracking-tight">{t("units.communes")}</h2>
        <p className="mt-1 text-sm text-[var(--color-muted-foreground)]">{t("units.communesHint")}</p>

        <div className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {!powiat ? (
            <p className="text-sm text-[var(--color-muted-foreground)]">{t("units.pickDistrict")}</p>
          ) : communes.isLoading ? (
            Array.from({ length: 6 }).map((_, i) => <Skeleton key={i} className="h-20 rounded-xl" />)
          ) : communes.data?.length ? (
            communes.data.map((c) => <CommuneCard key={c.code} commune={c} />)
          ) : (
            <p className="text-sm text-[var(--color-muted-foreground)]">{t("units.noCommunes")}</p>
          )}
        </div>
      </section>
    </div>
  );
}

function CommuneCard({ commune }: { commune: CommuneDto }) {
  const { t } = useTranslation("civic");
  return (
    <Link to={`/units/commune/${commune.code}`} className="group">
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
            {t("units.openChat")}
            <ArrowRight className="size-3.5" aria-hidden />
          </span>
        </CardContent>
      </Card>
    </Link>
  );
}
