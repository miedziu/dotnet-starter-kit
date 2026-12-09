import { useMemo, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, MapPin, Search, Vote } from "lucide-react";
import { listElectoralDistricts } from "@/api/civic";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";

export function HomePage() {
  const { t } = useTranslation("civic");
  const navigate = useNavigate();
  const [term, setTerm] = useState("");

  const districts = useQuery({
    queryKey: ["civic", "electoral-districts"],
    queryFn: () => listElectoralDistricts(),
    staleTime: 5 * 60_000,
  });

  const preview = useMemo(
    () => districts.data?.slice(0, 8) ?? [],
    [districts.data],
  );

  const submit = (event: React.FormEvent) => {
    event.preventDefault();
    navigate(term.trim() ? `/representatives?search=${encodeURIComponent(term.trim())}` : "/representatives");
  };

  return (
    <div>
      <section className="border-b border-[var(--color-border)]">
        <div className="mx-auto w-full max-w-6xl px-4 py-16 md:px-6 md:py-24">
          <p className="text-[11.5px] font-semibold uppercase tracking-[0.18em] text-[var(--color-muted-foreground)]">
            {t("home.eyebrow")}
          </p>
          <h1 className="mt-3 max-w-3xl font-display text-4xl font-semibold leading-tight tracking-tight md:text-5xl">
            {t("home.title")}
          </h1>
          <p className="mt-4 max-w-2xl text-base text-[var(--color-muted-foreground)]">
            {t("home.subtitle")}
          </p>

          <form onSubmit={submit} className="mt-8 flex max-w-xl flex-col gap-2 sm:flex-row">
            <Input
              value={term}
              onChange={(e) => setTerm(e.target.value)}
              placeholder={t("home.searchPlaceholder")}
              aria-label={t("home.searchPlaceholder")}
              className="h-11 flex-1 text-[14px]"
            />
            <Button type="submit" size="lg" className="h-11">
              <Search className="size-4" aria-hidden />
              {t("home.searchCta")}
            </Button>
          </form>

          <div className="mt-10 grid gap-3 sm:grid-cols-3">
            <Stat icon={<MapPin className="size-4" />} value={String(districts.data?.length ?? 41)} label={t("home.statDistricts")} />
            <Stat icon={<Vote className="size-4" />} value={t("home.statVoteValue")} label={t("home.statVote")} />
            <Stat icon={<ArrowRight className="size-4" />} value={t("home.statOpenValue")} label={t("home.statOpen")} />
          </div>
        </div>
      </section>

      <section className="mx-auto w-full max-w-6xl px-4 py-14 md:px-6">
        <div className="flex flex-wrap items-end justify-between gap-3">
          <div>
            <h2 className="font-display text-2xl font-semibold tracking-tight">{t("home.districtsTitle")}</h2>
            <p className="mt-1 text-sm text-[var(--color-muted-foreground)]">{t("home.districtsSubtitle")}</p>
          </div>
          <Button asChild variant="outline" size="sm">
            <Link to="/electoral-districts">
              {t("home.allDistricts")}
              <ArrowRight className="size-4" aria-hidden />
            </Link>
          </Button>
        </div>

        <div className="mt-6 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          {districts.isLoading
            ? Array.from({ length: 8 }).map((_, i) => (
                <Skeleton key={i} className="h-24 rounded-xl" />
              ))
            : preview.map((d) => (
                <Link key={d.id} to={`/electoral-districts/${d.id}`} className="group">
                  <Card className="h-full transition-colors group-hover:border-[var(--color-primary)]">
                    <CardContent className="p-4">
                      <span className="font-mono text-[11px] uppercase tracking-wider text-[var(--color-muted-foreground)]">
                        {d.code}
                      </span>
                      <p className="mt-1 line-clamp-2 text-sm font-medium">{d.name}</p>
                      <p className="mt-2 text-xs text-[var(--color-muted-foreground)]">
                        {t("districts.seat")}: {d.seatCity ?? "—"}
                      </p>
                    </CardContent>
                  </Card>
                </Link>
              ))}
        </div>
      </section>

      <section className="border-t border-[var(--color-border)] bg-[var(--color-muted)]/40">
        <div className="mx-auto grid w-full max-w-6xl gap-6 px-4 py-14 md:grid-cols-3 md:px-6">
          <HowTo step="01" title={t("home.how1Title")} body={t("home.how1Body")} />
          <HowTo step="02" title={t("home.how2Title")} body={t("home.how2Body")} />
          <HowTo step="03" title={t("home.how3Title")} body={t("home.how3Body")} />
        </div>
      </section>
    </div>
  );
}

function Stat({ icon, value, label }: { icon: React.ReactNode; value: string; label: string }) {
  return (
    <div className="rounded-xl border border-[var(--color-border)] bg-[var(--color-card)] p-4">
      <div className="flex items-center gap-2 text-[var(--color-muted-foreground)]">{icon}</div>
      <p className="mt-2 text-2xl font-semibold tracking-tight">{value}</p>
      <p className="text-xs text-[var(--color-muted-foreground)]">{label}</p>
    </div>
  );
}

function HowTo({ step, title, body }: { step: string; title: string; body: string }) {
  return (
    <div>
      <span className="font-mono text-xs text-[var(--color-primary)]">{step}</span>
      <h3 className="mt-2 font-display text-lg font-semibold tracking-tight">{title}</h3>
      <p className="mt-1 text-sm text-[var(--color-muted-foreground)]">{body}</p>
    </div>
  );
}
