import { useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowRight, Loader2, Search, ThumbsDown, ThumbsUp } from "lucide-react";
import { toast } from "sonner";
import {
  createProposal,
  listPendingProposals,
  searchProposals,
  setProposalApproval,
  type CreateProposalInput,
} from "@/api/civic";
import { useAuth } from "@/auth/use-auth";
import { ApiRequestError } from "@/lib/api-client";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import {
  ProposalScopeSelect,
  type ProposalScopeValue,
} from "@/components/civic/territory-select";

function errorText(error: unknown, fallback: string): string {
  if (error instanceof ApiRequestError) {
    return error.problem?.detail ?? error.problem?.title ?? error.message;
  }
  return fallback;
}

const PAGE_SIZE = 12;

export function ProposalsPage() {
  const { t } = useTranslation("civic");
  const { user, isAuthenticated } = useAuth();
  const queryClient = useQueryClient();
  const [params, setParams] = useSearchParams();
  const [scope, setScope] = useState<ProposalScopeValue>({ level: "Country", scopeId: 1 });
  const [proposalType, setProposalType] = useState("Perpetual");

  const term = params.get("search") ?? "";
  const [draft, setDraft] = useState(term);
  const page = Math.max(1, Number(params.get("page") ?? "1") || 1);

  const proposals = useQuery({
    queryKey: ["civic", "proposals", { term, page }, user?.id ?? "anonymous"],
    queryFn: () =>
      searchProposals({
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

  const pending = useQuery({
    queryKey: ["civic", "proposals", "pending", user?.id ?? "anonymous"],
    queryFn: () => listPendingProposals(1, 20),
    enabled: isAuthenticated,
  });

  const invalidateProposals = () => {
    void queryClient.invalidateQueries({ queryKey: ["civic", "proposals"] });
    void queryClient.invalidateQueries({ queryKey: ["civic", "profile"] });
  };

  const create = useMutation({
    mutationFn: (input: CreateProposalInput) => createProposal(input),
    onSuccess: () => {
      toast.success(t("proposals.created"));
      invalidateProposals();
    },
    onError: (e) => toast.error(errorText(e, t("proposals.createError"))),
  });

  const approval = useMutation({
    mutationFn: (input: { id: string; approve: boolean }) =>
      setProposalApproval(input.id, input.approve),
    onSuccess: () => {
      toast.success(t("proposals.created"));
      invalidateProposals();
    },
    onError: (e) => toast.error(errorText(e, t("proposals.createError"))),
  });

  const totalPages = proposals.data?.totalPages ?? 0;

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-12 md:px-6">
      <header className="max-w-2xl">
        <h1 className="font-display text-3xl font-semibold tracking-tight">{t("proposals.title")}</h1>
        <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">{t("proposals.subtitle")}</p>
      </header>

      {isAuthenticated ? (
        <Card className="mt-6">
          <CardContent className="p-5">
            <h2 className="font-display text-lg font-semibold">{t("proposals.createTitle")}</h2>
            <form
              className="mt-4 grid gap-3"
              onSubmit={(event) => {
                event.preventDefault();
                const form = new FormData(event.currentTarget);
                const endDate = String(form.get("endDate") ?? "");
                create.mutate({
                  title: String(form.get("title") ?? "").trim(),
                  description: String(form.get("description") ?? "").trim(),
                  scopeLevel: scope.level,
                  scopeId: scope.scopeId,
                  proposalType,
                  endDateUtc:
                    proposalType === "Dated" && endDate
                      ? new Date(endDate).toISOString()
                      : null,
                });
                event.currentTarget.reset();
              }}
            >
              <Input
                name="title"
                required
                maxLength={200}
                placeholder={t("proposals.titleLabel")}
                aria-label={t("proposals.titleLabel")}
                className="h-10"
              />
              <textarea
                name="description"
                required
                maxLength={4000}
                placeholder={t("proposals.descriptionLabel")}
                aria-label={t("proposals.descriptionLabel")}
                className="h-24 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm"
              />
              <ProposalScopeSelect value={scope} onChange={setScope} />
              <div className="flex flex-wrap items-center gap-3">
                <label className="text-sm">
                  <span className="mr-2 text-[var(--color-muted-foreground)]">
                    {t("proposals.typeLabel")}
                  </span>
                  <select
                    value={proposalType}
                    onChange={(e) => setProposalType(e.target.value)}
                    className="h-10 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm"
                  >
                    <option value="Perpetual">{t("proposals.typePerpetual")}</option>
                    <option value="Dated">{t("proposals.typeDated")}</option>
                  </select>
                </label>
                {proposalType === "Dated" ? (
                  <label className="text-sm">
                    <span className="mr-2 text-[var(--color-muted-foreground)]">
                      {t("proposals.endDateLabel")}
                    </span>
                    <input
                      name="endDate"
                      type="datetime-local"
                      required
                      className="h-10 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm"
                    />
                  </label>
                ) : null}
              </div>
              <div>
                <Button type="submit" className="h-10" disabled={create.isPending || scope.scopeId <= 0}>
                  {create.isPending ? <Loader2 className="size-4 animate-spin" aria-hidden /> : null}
                  {t("proposals.createCta")}
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>
      ) : null}

      <form onSubmit={onSubmit} className="mt-6 flex max-w-xl gap-2">
        <Input
          value={draft}
          onChange={(e) => setDraft(e.target.value)}
          placeholder={t("proposals.searchPlaceholder")}
          aria-label={t("proposals.searchPlaceholder")}
          className="h-10"
        />
        <Button type="submit" variant="secondary" className="h-10">
          <Search className="size-4" aria-hidden />
          {t("proposals.searchCta")}
        </Button>
      </form>

      <p className="mt-4 text-xs text-[var(--color-muted-foreground)]">
        {t("proposals.resultCount", { count: proposals.data?.totalCount ?? 0 })}
      </p>

      <div className="mt-4 grid gap-3 sm:grid-cols-2">
        {proposals.isLoading
          ? Array.from({ length: 4 }).map((_, i) => <Skeleton key={i} className="h-40 rounded-xl" />)
          : proposals.data?.items.length
            ? proposals.data.items.map((d) => (
                <Card key={d.id} className="h-full">
                  <CardContent className="flex h-full flex-col p-5">
                    <div className="flex items-center justify-between gap-2">
                      <span className="inline-flex items-center gap-1.5 rounded-full bg-[var(--color-primary-soft)] px-2 py-0.5 text-[11px] font-medium text-[var(--color-primary)]">
                        <ThumbsUp className="size-3" aria-hidden />
                        {t("proposals.votes", { count: d.voteCount })}
                      </span>
                      <span className="text-[11px] text-[var(--color-muted-foreground)]">
                        {d.isOpen ? t("proposals.open") : t("proposals.closed")}
                      </span>
                    </div>
                    <h2 className="mt-3 font-display text-lg font-semibold tracking-tight">{d.title}</h2>
                    <p className="mt-1 line-clamp-3 text-sm text-[var(--color-muted-foreground)]">
                      {d.description}
                    </p>
                    <Link
                      to={`/proposals/${d.id}`}
                      className="mt-auto inline-flex items-center gap-1 pt-4 text-xs font-medium text-[var(--color-primary)] hover:underline"
                    >
                      {t("proposals.view")}
                      <ArrowRight className="size-3.5" aria-hidden />
                    </Link>
                  </CardContent>
                </Card>
              ))
            : (
              <p className="text-sm text-[var(--color-muted-foreground)]">{t("proposals.empty")}</p>
            )}
      </div>

      {isAuthenticated ? (
        <section className="mt-10">
          <h2 className="font-display text-xl font-semibold">{t("proposals.pendingTitle")}</h2>
          <p className="mt-1 max-w-2xl text-sm text-[var(--color-muted-foreground)]">
            {t("proposals.pendingBody")}
          </p>
          <div className="mt-4 grid gap-3 sm:grid-cols-2">
            {pending.data?.items.length ? (
              pending.data.items.map((d) => (
                <Card key={d.id} className="h-full">
                  <CardContent className="flex h-full flex-col p-5">
                    <div className="flex items-center justify-between gap-2">
                      <span className="text-[11px] font-medium text-[var(--color-muted-foreground)]">
                        {d.scopeName} · {d.scopeLevel}
                      </span>
                      <span className="text-[11px] text-[var(--color-muted-foreground)]">
                        {t("proposals.approvalProgress", {
                          weight: d.approvalWeight,
                          threshold: d.approvalThreshold,
                        })}
                      </span>
                    </div>
                    <h3 className="mt-2 font-display text-base font-semibold">{d.title}</h3>
                    <p className="mt-1 line-clamp-3 text-sm text-[var(--color-muted-foreground)]">
                      {d.description}
                    </p>
                    <div className="mt-auto flex flex-wrap gap-2 pt-4">
                      <Link
                        to={`/proposals/${d.id}`}
                        className="inline-flex items-center text-xs font-medium text-[var(--color-primary)] hover:underline"
                      >
                        {t("proposals.view")}
                      </Link>
                      {!d.isAuthor ? (
                        <>
                          <Button
                            type="button"
                            size="sm"
                            variant="outline"
                            disabled={approval.isPending}
                            onClick={() => approval.mutate({ id: d.id, approve: true })}
                          >
                            <ThumbsUp className="size-3.5" aria-hidden />
                            {t("proposals.approve")}
                          </Button>
                          <Button
                            type="button"
                            size="sm"
                            variant="outline"
                            disabled={approval.isPending}
                            onClick={() => approval.mutate({ id: d.id, approve: false })}
                          >
                            <ThumbsDown className="size-3.5" aria-hidden />
                            {t("proposals.disapprove")}
                          </Button>
                        </>
                      ) : null}
                    </div>
                  </CardContent>
                </Card>
              ))
            ) : (
              <p className="text-sm text-[var(--color-muted-foreground)]">
                {pending.isLoading ? "…" : t("proposals.pendingEmpty")}
              </p>
            )}
          </div>
        </section>
      ) : null}

      {totalPages > 1 ? (
        <div className="mt-8 flex items-center justify-center gap-3">
          <Button
            variant="outline"
            size="sm"
            disabled={page <= 1}
            onClick={() => update({ page: String(page - 1) })}
          >
            {t("proposals.previous")}
          </Button>
          <span className="text-xs text-[var(--color-muted-foreground)]">
            {t("proposals.pageOf", { page, total: totalPages })}
          </span>
          <Button
            variant="outline"
            size="sm"
            disabled={page >= totalPages}
            onClick={() => update({ page: String(page + 1) })}
          >
            {t("proposals.next")}
          </Button>
        </div>
      ) : null}
    </div>
  );
}
