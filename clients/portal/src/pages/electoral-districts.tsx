import { useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, MapPin } from "lucide-react";
import { listElectoralDistricts } from "@/api/civic";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";

export function ElectoralDistrictsPage() {
  const { t } = useTranslation("civic");
  const [term, setTerm] = useState("");

  const districts = useQuery({
    queryKey: ["civic", "electoral-districts", term],
    queryFn: () => listElectoralDistricts(term.trim() || undefined),
    staleTime: 5 * 60_000,
  });

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-12 md:px-6">
      <header className="max-w-2xl">
        <h1 className="font-display text-3xl font-semibold tracking-tight">{t("districts.title")}</h1>
        <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">{t("districts.subtitle")}</p>
      </header>

      <div className="mt-6 max-w-md">
        <Input
          value={term}
          onChange={(e) => setTerm(e.target.value)}
          placeholder={t("districts.searchPlaceholder")}
          aria-label={t("districts.searchPlaceholder")}
          className="h-10"
        />
      </div>

      <div className="mt-6 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
        {districts.isLoading
          ? Array.from({ length: 9 }).map((_, i) => <Skeleton key={i} className="h-28 rounded-xl" />)
          : districts.data?.length
            ? districts.data.map((d) => (
                <Link key={d.id} to={`/electoral-districts/${d.id}`} className="group">
                  <Card className="h-full transition-colors group-hover:border-[var(--color-primary)]">
                    <CardContent className="flex h-full flex-col p-4">
                      <div className="flex items-center justify-between">
                        <span className="font-mono text-[11px] uppercase tracking-wider text-[var(--color-muted-foreground)]">
                          {d.code}
                        </span>
                        <span className="text-xs text-[var(--color-muted-foreground)]">
                          {t("districts.candidates", { count: d.representativeCount })}
                        </span>
                      </div>
                      <p className="mt-2 font-medium">{d.name}</p>
                      <p className="mt-1 flex items-center gap-1.5 text-xs text-[var(--color-muted-foreground)]">
                        <MapPin className="size-3.5" aria-hidden />
                        {d.seatCity ?? t("districts.noSeat")}
                      </p>
                      <span className="mt-auto inline-flex items-center gap-1 pt-3 text-xs font-medium text-[var(--color-primary)]">
                        {t("districts.view")}
                        <ArrowRight className="size-3.5" aria-hidden />
                      </span>
                    </CardContent>
                  </Card>
                </Link>
              ))
            : (
              <p className="text-sm text-[var(--color-muted-foreground)]">{t("districts.empty")}</p>
            )}
      </div>
    </div>
  );
}
