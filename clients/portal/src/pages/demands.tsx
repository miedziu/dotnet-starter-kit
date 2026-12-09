import { useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, Search, ThumbsUp } from "lucide-react";
import { searchDemands } from "@/api/civic";
import { useAuth } from "@/auth/use-auth";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";

const PAGE_SIZE = 12;

export function DemandsPage() {
  const { t } = useTranslation("civic");
  const { user } = useAuth();
  const [params, setParams] = useSearchParams();

  const term = params.get("search") ?? "";
  const [draft, setDraft] = useState(term);
  const page = Math.max(1, Number(params.get("page") ?? "1") || 1);

  const demands = useQuery({
    queryKey: ["civic", "demands", { term, page }, user?.id ?? "anonymous"],
    queryFn: () =>
      searchDemands({
        search: term || undefined,
        pageNumber: page,
        pageSize: PAGE_SIZE,
        sortBy: "votes",
        sortDir: "desc",
      }),
    placeholderData: (prev) => prev,
  });

  const update = (next: Record<string, string | null>) => {
    const merged = new URLSearchParams(params);
    for (const [key, value] of Object.entries(next)) {
      if (value) merged.set(key, value);
      else merged.delete(key);
    }
    setParams(merged, { replace: true });
  };

  const onSubmit = (event: React.FormEvent) => {
    event.preventDefault();
    update({ search: draft.trim() || null, page: null });
  };

  const totalPages = demands.data?.totalPages ?? 0;

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-12 md:px-6">
      <header className="max-w-2xl">
        <h1 className="font-display text-3xl font-semibold tracking-tight">{t("demands.title")}</h1>
        <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">{t("demands.subtitle")}</p>
      </header>

      <form onSubmit={onSubmit} className="mt-6 flex max-w-xl gap-2">
        <Input
          value={draft}
          onChange={(e) => setDraft(e.target.value)}
          placeholder={t("demands.searchPlaceholder")}
          aria-label={t("demands.searchPlaceholder")}
          className="h-10"
        />
        <Button type="submit" variant="secondary" className="h-10">
          <Search className="size-4" aria-hidden />
          {t("demands.searchCta")}
        </Button>
      </form>

      <p className="mt-4 text-xs text-[var(--color-muted-foreground)]">
        {t("demands.resultCount", { count: demands.data?.totalCount ?? 0 })}
      </p>

      <div className="mt-4 grid gap-3 sm:grid-cols-2">
        {demands.isLoading
          ? Array.from({ length: 4 }).map((_, i) => <Skeleton key={i} className="h-40 rounded-xl" />)
          : demands.data?.items.length
            ? demands.data.items.map((d) => (
                <Card key={d.id} className="h-full">
                  <CardContent className="flex h-full flex-col p-5">
                    <div className="flex items-center justify-between gap-2">
                      <span className="inline-flex items-center gap-1.5 rounded-full bg-[var(--color-primary-soft)] px-2 py-0.5 text-[11px] font-medium text-[var(--color-primary)]">
                        <ThumbsUp className="size-3" aria-hidden />
                        {t("demands.votes", { count: d.voteCount })}
                      </span>
                      <span className="text-[11px] text-[var(--color-muted-foreground)]">
                        {d.isOpen ? t("demands.open") : t("demands.closed")}
                      </span>
                    </div>
                    <h2 className="mt-3 font-display text-lg font-semibold tracking-tight">{d.title}</h2>
                    <p className="mt-1 line-clamp-3 text-sm text-[var(--color-muted-foreground)]">
                      {d.description}
                    </p>
                    <Link
                      to={`/demands/${d.id}`}
                      className="mt-auto inline-flex items-center gap-1 pt-4 text-xs font-medium text-[var(--color-primary)] hover:underline"
                    >
                      {t("demands.view")}
                      <ArrowRight className="size-3.5" aria-hidden />
                    </Link>
                  </CardContent>
                </Card>
              ))
            : (
              <p className="text-sm text-[var(--color-muted-foreground)]">{t("demands.empty")}</p>
            )}
      </div>

      {totalPages > 1 ? (
        <div className="mt-8 flex items-center justify-center gap-3">
          <Button
            variant="outline"
            size="sm"
            disabled={page <= 1}
            onClick={() => update({ page: String(page - 1) })}
          >
            {t("demands.previous")}
          </Button>
          <span className="text-xs text-[var(--color-muted-foreground)]">
            {t("demands.pageOf", { page, total: totalPages })}
          </span>
          <Button
            variant="outline"
            size="sm"
            disabled={page >= totalPages}
            onClick={() => update({ page: String(page + 1) })}
          >
            {t("demands.next")}
          </Button>
        </div>
      ) : null}
    </div>
  );
}
