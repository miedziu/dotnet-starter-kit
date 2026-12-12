import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, MapPin, Search, ThumbsUp, UserRound, Vote } from "lucide-react";
import {
  getMyCivicProfile,
  listElectoralDistricts,
  searchCandidates,
  searchProposals,
} from "@/api/civic";
import { useAuth } from "@/auth/use-auth";
import { ApiRequestError } from "@/lib/api-client";
import { ErrorBand } from "@/components/list/error-band";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";

function errorText(error: unknown, fallback: string): string {
  if (error instanceof ApiRequestError) {
    return error.problem?.detail ?? error.problem?.title ?? error.message;
  }
  return fallback;
}

export function HomePage() {
  const { t } = useTranslation("civic");
  const { isAuthenticated } = useAuth();
  const navigate = useNavigate();
  const [term, setTerm] = useState("");

  const districts = useQuery({
    queryKey: ["civic", "electoral-districts"],
    queryFn: () => listElectoralDistricts(),
    staleTime: 5 * 60_000,
  });

  const proposals = useQuery({
    queryKey: ["civic", "proposals", "home-top", isAuthenticated ? "Mine" : "all"],
    queryFn: () =>
      searchProposals({
        sortBy: "votes",
        pageSize: 6,
        scopeMode: isAuthenticated ? "Mine" : undefined,
      }),
    staleTime: 60_000,
  });

  const myProfile = useQuery({
    queryKey: ["civic", "profile", "me"],
    queryFn: getMyCivicProfile,
    enabled: isAuthenticated,
    staleTime: 60_000,
  });

  const candidates = useQuery({
    queryKey: [
      "civic",
      "candidates",
      "home-leaders",
      myProfile.data?.electoralDistrictId ?? "all",
    ],
    queryFn: () =>
      searchCandidates({
        pageSize: 6,
        sortBy: "created",
        sortDir: "desc",
        electoralDistrictId: myProfile.data?.electoralDistrictId ?? undefined,
      }),
    enabled: !isAuthenticated || !myProfile.isLoading,
    staleTime: 60_000,
  });

  const submit = (event: React.FormEvent) => {
    event.preventDefault();
    navigate(term.trim() ? `/candidates?search=${encodeURIComponent(term.trim())}` : "/candidates");
  };

  return (
    <div>
      <section className="border-b border-[var(--color-border)]">
        <div className="mx-auto w-full max-w-6xl px-4 py-16 md:px-6 md:py-24">
          <p className="text-sm italic text-[var(--color-muted-foreground)]">
            „Do triumfu zła wystarczy bierności ludzi dobrych” – Edmund Burke
          </p>
          <h1 className="mt-3 max-w-3xl font-display text-4xl font-semibold leading-tight tracking-tight md:text-5xl">
            Czas zjednoczyć dobrych ludzi wobec patologii obecnego systemu!
          </h1>
          <p className="mt-4 max-w-2xl text-base font-medium text-[var(--color-primary)]">
            Chcesz żyć w normalnym kraju? Masz dość absurdów III RP? Nie jesteś sam!
          </p>
          <p className="mt-4 max-w-3xl text-[15px] leading-relaxed text-[var(--color-muted-foreground)]">
            To my, polskie społeczeństwo, które ma już dość chorego systemu, jaki stworzyły nam tzw.
            „elity III RP”. Zabetonowanemu układowi partyjnemu i obecnej klasie politycznej już
            dziękujemy! Dość hipokryzji, obłudy i zakłamania polityków oraz mediów. Tu ustalimy
            wspólnie priorytety zmian i połączymy siły, żeby przywrócić w Polsce normalność. To my —
            normalni, zwykli ludzie chcący żyć uczciwie i godnie — jesteśmy w Polsce większością i
            czas to sobie uświadomić!
          </p>

          <div className="mt-6 flex flex-wrap gap-2">
            <Button asChild size="lg">
              <Link to="/about">Zobacz więcej</Link>
            </Button>
            {!isAuthenticated ? (
              <Button asChild size="lg" variant="outline">
                <Link to="/register">Przyłącz się</Link>
              </Button>
            ) : null}
          </div>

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
        <h2 className="font-display text-2xl font-semibold tracking-tight">
          Priorytety zmian – najpopularniejsze propozycje
        </h2>

        {proposals.isError ? (
          <div className="mt-6">
            <ErrorBand message={errorText(proposals.error, "Nie udało się wczytać propozycji.")} />
          </div>
        ) : null}

        <div className="mt-6 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {proposals.isLoading
            ? Array.from({ length: 6 }).map((_, i) => <Skeleton key={i} className="h-40 rounded-xl" />)
            : proposals.data?.items.length
              ? proposals.data.items.map((d) => (
                  <Link key={d.id} to={`/proposals/${d.id}`} className="group">
                    <Card className="h-full transition-colors group-hover:border-[var(--color-primary)]">
                      <CardContent className="flex h-full flex-col p-5">
                        <span className="inline-flex w-fit items-center gap-1.5 rounded-full bg-[var(--color-primary-soft)] px-2 py-0.5 text-[11px] font-medium text-[var(--color-primary)]">
                          <ThumbsUp className="size-3" aria-hidden />
                          {t("proposals.votes", { count: d.voteCount })}
                        </span>
                        <h3 className="mt-3 font-display text-lg font-semibold tracking-tight">{d.title}</h3>
                        <p className="mt-1 line-clamp-3 text-sm text-[var(--color-muted-foreground)]">
                          {d.description}
                        </p>
                      </CardContent>
                    </Card>
                  </Link>
                ))
              : (
                <p className="text-sm text-[var(--color-muted-foreground)]">
                  Nie ma jeszcze żadnych propozycji.
                </p>
              )}
        </div>

        <div className="mt-6">
          <Button asChild>
            <Link to="/proposals">
              Zobacz propozycje użytkowników
              <ArrowRight className="size-4" aria-hidden />
            </Link>
          </Button>
        </div>
      </section>

      <section className="border-t border-[var(--color-border)] bg-[var(--color-muted)]/40">
        <div className="mx-auto w-full max-w-6xl px-4 py-14 md:px-6">
          <h2 className="font-display text-2xl font-semibold tracking-tight">
            Lista społeczna – co to takiego?
          </h2>
          <p className="mt-3 max-w-3xl text-[15px] leading-relaxed text-[var(--color-muted-foreground)]">
            Lista Społeczna to wspólna, niezależna lista wyborcza tworzona oddolnie w 41 okręgach,
            dzięki której obywatele mogą startować do Sejmu na równych zasadach, bez narzucanych
            odgórnie kandydatów przez partie. Kandydatów w okręgach wyłaniają jawne prawybory, a wyborcy
            sami decydują, kto znajdzie się najwyżej na liście. Jej celem jest odebranie władzy partiom
            i przekazanie jej suwerenowi — obywatelom.
          </p>
          <div className="mt-5">
            <Button asChild variant="outline">
              <Link to="/about">
                Poznaj zasady Listy Społecznej
                <ArrowRight className="size-4" aria-hidden />
              </Link>
            </Button>
          </div>
        </div>
      </section>

      <section className="mx-auto w-full max-w-6xl px-4 py-14 md:px-6">
        <h2 className="font-display text-2xl font-semibold tracking-tight">
          Reprezentanci i liderzy
        </h2>

        {candidates.isError ? (
          <div className="mt-6">
            <ErrorBand message={errorText(candidates.error, "Nie udało się wczytać reprezentantów.")} />
          </div>
        ) : null}

        <div className="mt-6 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {candidates.isLoading
            ? Array.from({ length: 6 }).map((_, i) => <Skeleton key={i} className="h-44 rounded-xl" />)
            : candidates.data?.items.length
              ? candidates.data.items.map((r) => (
                  <Link key={r.id} to={`/candidates/${r.id}`} className="group">
                    <Card className="h-full transition-colors group-hover:border-[var(--color-primary)]">
                      <CardContent className="flex h-full flex-col p-5">
                        <div className="flex items-center gap-3">
                          <span className="grid size-11 shrink-0 place-items-center overflow-hidden rounded-full bg-[var(--color-primary-soft)] text-[var(--color-primary)]">
                            {r.photoUrl ? (
                              <img src={r.photoUrl} alt="" className="size-full object-cover" />
                            ) : (
                              <UserRound className="size-5" aria-hidden />
                            )}
                          </span>
                          <div className="min-w-0">
                            <p className="truncate font-medium">{r.fullName}</p>
                            <p className="truncate text-xs text-[var(--color-muted-foreground)]">
                              {r.party ?? t("candidates.independent")}
                            </p>
                          </div>
                        </div>
                        <p className="mt-3 flex items-center gap-1.5 text-xs text-[var(--color-muted-foreground)]">
                          <MapPin className="size-3.5" aria-hidden />
                          {r.electoralDistrictName}
                        </p>
                        {r.bio ? (
                          <p className="mt-2 line-clamp-3 text-sm text-[var(--color-muted-foreground)]">{r.bio}</p>
                        ) : null}
                      </CardContent>
                    </Card>
                  </Link>
                ))
              : (
                <p className="text-sm text-[var(--color-muted-foreground)]">
                  Nie ma jeszcze żadnych reprezentantów.
                </p>
              )}
        </div>

        <div className="mt-6">
          <Button asChild>
            <Link to="/candidates">
              Zobacz wszystkich reprezentantów
              <ArrowRight className="size-4" aria-hidden />
            </Link>
          </Button>
        </div>
      </section>

      <section className="border-t border-[var(--color-border)]">
        <div className="mx-auto w-full max-w-6xl px-4 py-14 md:px-6">
          <Link to="/electoral-districts" className="group block">
            <Card className="transition-colors group-hover:border-[var(--color-primary)]">
              <CardContent className="flex items-center justify-between gap-4 p-5">
                <div>
                  <h2 className="font-display text-xl font-semibold tracking-tight">
                    Okręgi wyborcze — zobacz mapę
                  </h2>
                  <p className="mt-1 text-sm text-[var(--color-muted-foreground)]">
                    41 okręgów wyborczych do Sejmu — kliknij, aby zobaczyć mapę i kandydatów w każdym
                    okręgu.
                  </p>
                </div>
                <ArrowRight className="size-5 shrink-0 text-[var(--color-primary)]" aria-hidden />
              </CardContent>
            </Card>
          </Link>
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
