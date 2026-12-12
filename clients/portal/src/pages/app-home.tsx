import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, MapPin, Megaphone, UserRound } from "lucide-react";
import { listElectoralDistricts, searchCandidates } from "@/api/civic";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { useAuth } from "@/auth/use-auth";

/**
 * Signed-in landing page. Kept deliberately small: the product's centre of
 * gravity is the public browse pages; this view summarises what is available
 * and routes back into them.
 */
export function AppHomePage() {
  const { t } = useTranslation("civic");
  const { user } = useAuth();

  const districts = useQuery({
    queryKey: ["civic", "electoral-districts"],
    queryFn: () => listElectoralDistricts(),
    staleTime: 5 * 60_000,
  });

  const candidates = useQuery({
    queryKey: ["civic", "candidates", "latest"],
    queryFn: () => searchCandidates({ pageSize: 5, sortBy: "created", sortDir: "desc" }),
    staleTime: 60_000,
  });

  return (
    <div className="mx-auto w-full max-w-5xl space-y-6">
      <header>
        <p className="text-[11.5px] font-semibold uppercase tracking-[0.18em] text-[var(--color-muted-foreground)]">
          {t("account.eyebrow")}
        </p>
        <h1 className="mt-1 font-display text-2xl font-semibold tracking-tight">
          {t("account.welcome", { name: user?.name ?? user?.email ?? "" })}
        </h1>
        <p className="mt-1 text-sm text-[var(--color-muted-foreground)]">{t("account.subtitle")}</p>
      </header>

      <div className="grid gap-3 sm:grid-cols-2">
        <Card>
          <CardContent className="p-5">
            <div className="flex items-center gap-2 text-[var(--color-muted-foreground)]">
              <MapPin className="size-4" aria-hidden />
              <span className="text-xs font-medium uppercase tracking-wider">{t("account.districts")}</span>
            </div>
            <p className="mt-2 text-3xl font-semibold tracking-tight">
              {districts.isLoading ? "—" : districts.data?.length ?? 0}
            </p>
            <Button asChild variant="outline" size="sm" className="mt-4">
              <Link to="/electoral-districts">
                {t("account.browseDistricts")}
                <ArrowRight className="size-4" aria-hidden />
              </Link>
            </Button>
          </CardContent>
        </Card>
        <Card>
          <CardContent className="p-5">
            <div className="flex items-center gap-2 text-[var(--color-muted-foreground)]">
              <UserRound className="size-4" aria-hidden />
              <span className="text-xs font-medium uppercase tracking-wider">{t("account.candidates")}</span>
            </div>
            <p className="mt-2 text-3xl font-semibold tracking-tight">
              {candidates.isLoading ? "—" : candidates.data?.totalCount ?? 0}
            </p>
            <Button asChild variant="outline" size="sm" className="mt-4">
              <Link to="/candidates">
                {t("account.browseCandidates")}
                <ArrowRight className="size-4" aria-hidden />
              </Link>
            </Button>
          </CardContent>
        </Card>
      </div>

      <section>
        <h2 className="font-display text-lg font-semibold tracking-tight">{t("account.latest")}</h2>
        <div className="mt-3 space-y-2">
          {candidates.isLoading ? (
            Array.from({ length: 3 }).map((_, i) => <Skeleton key={i} className="h-14 rounded-lg" />)
          ) : candidates.data?.items.length ? (
            candidates.data.items.map((r) => (
              <Link
                key={r.id}
                to={`/candidates/${r.id}`}
                className="flex items-center justify-between rounded-lg border border-[var(--color-border)] bg-[var(--color-card)] px-4 py-3 transition-colors hover:border-[var(--color-primary)]"
              >
                <span className="min-w-0">
                  <span className="block truncate text-sm font-medium">{r.fullName}</span>
                  <span className="block truncate text-xs text-[var(--color-muted-foreground)]">
                    {r.electoralDistrictName}
                  </span>
                </span>
                <ArrowRight className="size-4 shrink-0 text-[var(--color-muted-foreground)]" aria-hidden />
              </Link>
            ))
          ) : (
            <p className="text-sm text-[var(--color-muted-foreground)]">{t("account.empty")}</p>
          )}
        </div>
      </section>

      <section className="rounded-xl border border-[var(--color-border)] bg-[var(--color-muted)]/40 p-5">
        <div className="flex items-center gap-2">
          <Megaphone className="size-4 text-[var(--color-muted-foreground)]" aria-hidden />
          <h2 className="font-display text-sm font-semibold">Postulaty i reprezentanci</h2>
        </div>
        <p className="mt-1 text-sm text-[var(--color-muted-foreground)]">
          Przeglądanie jest publiczne, a głosowanie wymaga konta. Na listach postulatów i
          reprezentantów możesz zawęzić widok do swojego terytorium za pomocą paska zakresu
          przeglądania.
        </p>
        <div className="mt-4 flex flex-wrap gap-2">
          <Button asChild variant="outline" size="sm">
            <Link to="/proposals">
              Postulaty
              <ArrowRight className="size-4" aria-hidden />
            </Link>
          </Button>
          <Button asChild variant="outline" size="sm">
            <Link to="/candidates">
              Reprezentanci
              <ArrowRight className="size-4" aria-hidden />
            </Link>
          </Button>
        </div>
      </section>
    </div>
  );
}
