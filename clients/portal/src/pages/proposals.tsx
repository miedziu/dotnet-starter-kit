import { useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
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
import {
  BrowsingScopeBar,
  type BrowsingScope,
} from "@/components/civic/browsing-scope";
import { t } from "@/locales/pl";

function errorText(error: unknown, fallback: string): string {
  if (error instanceof ApiRequestError) {
    return error.problem?.detail ?? error.problem?.title ?? error.message;
  }
  return fallback;
}

const PAGE_SIZE = 12;

type ProposalScopeMode = "Mine" | "SameLevel" | "All";

function parseTags(value: string): string[] {
  return value
    .split(",")
    .map((tag) => tag.trim())
    .filter(Boolean);
}

export function ProposalsPage() {
  const { user, isAuthenticated } = useAuth();
  const queryClient = useQueryClient();
  const [params, setParams] = useSearchParams();
  const [scope, setScope] = useState<ProposalScopeValue>({ level: "Country", scopeId: 1 });
  const [proposalType, setProposalType] = useState("Perpetual");
  const [browsingScope, setBrowsingScope] = useState<BrowsingScope>({ mode: "mine" });
  const [scopeMode, setScopeMode] = useState<ProposalScopeMode>("Mine");

  const term = params.get("search") ?? "";
  const [draft, setDraft] = useState(term);
  const tag = params.get("tag") ?? "";
  const [draftTag, setDraftTag] = useState(tag);
  const page = Math.max(1, Number(params.get("page") ?? "1") || 1);

  // SameLevel filters by the picked segment's level only; a specific segment
  // otherwise applies exactly (level + id). Anonymous visitors omit scopeMode.
  const specificScope = browsingScope.mode === "specific" ? browsingScope : null;
  const effectiveScopeMode = isAuthenticated ? scopeMode : undefined;
  const effectiveScopeLevel =
    isAuthenticated && specificScope ? specificScope.level : undefined;
  const effectiveScopeId =
    isAuthenticated && specificScope && scopeMode !== "SameLevel"
      ? specificScope.scopeId
      : undefined;

  const proposals = useQuery({
    queryKey: [
      "civic",
      "proposals",
      {
        term,
        page,
        tag: tag || undefined,
        scopeMode: effectiveScopeMode,
        scopeLevel: effectiveScopeLevel,
        scopeId: effectiveScopeId,
      },
      user?.id ?? "anonymous",
    ],
    queryFn: () =>
      searchProposals({
        search: term || undefined,
        pageNumber: page,
        pageSize: PAGE_SIZE,
        sortBy: "votes",
        sortDir: "desc",
        scopeMode: effectiveScopeMode,
        scopeLevel: effectiveScopeLevel,
        scopeId: effectiveScopeId,
        tag: tag.trim() || undefined,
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
    update({
      search: draft.trim() || null,
      tag: draftTag.trim() || null,
      page: null,
    });
  };

  const handleBrowsingScopeChange = (next: BrowsingScope) => {
    setBrowsingScope(next);
    if (next.mode === "all") {
      setScopeMode("All");
    } else if (next.mode === "specific" && scopeMode === "All") {
      setScopeMode("SameLevel");
    } else if (next.mode !== "specific" && scopeMode === "SameLevel") {
      setScopeMode("Mine");
    }
    update({ page: null });
  };

  const handleScopeModeChange = (next: ProposalScopeMode) => {
    setScopeMode(next);
    if (next === "Mine") {
      setBrowsingScope({ mode: "mine" });
    } else if (next === "All") {
      setBrowsingScope({ mode: "all" });
    }
    update({ page: null });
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
      toast.success(t("civic.proposals.created"));
      invalidateProposals();
    },
    onError: (e) => toast.error(errorText(e, t("civic.proposals.createError"))),
  });

  const approval = useMutation({
    mutationFn: (input: { id: string; approve: boolean }) =>
      setProposalApproval(input.id, input.approve),
    onSuccess: () => {
      toast.success(t("civic.proposals.created"));
      invalidateProposals();
    },
    onError: (e) => toast.error(errorText(e, t("civic.proposals.createError"))),
  });

  const totalPages = proposals.data?.totalPages ?? 0;

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-12 md:px-6">
      <header className="max-w-2xl">
        <h1 className="font-display text-3xl font-semibold tracking-tight">{t("civic.proposals.title")}</h1>
        <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">{t("civic.proposals.subtitle")}</p>
      </header>

      {isAuthenticated ? (
        <Card className="mt-6">
          <CardContent className="p-5">
            <h2 className="font-display text-lg font-semibold">{t("civic.proposals.createTitle")}</h2>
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
                  bodyMarkdown:
                    String(form.get("bodyMarkdown") ?? "").trim() || null,
                  tags: parseTags(String(form.get("tags") ?? "")),
                });
                event.currentTarget.reset();
              }}
            >
              <Input
                name="title"
                required
                maxLength={200}
                placeholder={t("civic.proposals.titleLabel")}
                aria-label={t("civic.proposals.titleLabel")}
                className="h-10"
              />
              <textarea
                name="description"
                required
                maxLength={4000}
                placeholder={t("civic.proposals.descriptionLabel")}
                aria-label={t("civic.proposals.descriptionLabel")}
                className="h-24 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm"
              />
              <label className="grid gap-1 text-sm">
                <span className="text-[var(--color-muted-foreground)]">
                  {t("civic.proposals.bodyLabel")}
                </span>
                <textarea
                  name="bodyMarkdown"
                  maxLength={20000}
                  className="h-28 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm"
                />
              </label>
              <label className="grid gap-1 text-sm" htmlFor="proposal-create-tags">
                <span className="text-[var(--color-muted-foreground)]">
                  {t("civic.proposals.tagsLabel")}
                </span>
                <Input
                  id="proposal-create-tags"
                  name="tags"
                  placeholder={t("civic.proposals.tagsPlaceholder")}
                  aria-label={t("civic.proposals.tagsLabel")}
                  className="h-10"
                />
                <span className="text-xs text-[var(--color-muted-foreground)]">
                  {t("civic.proposals.tagsPlaceholder")}
                </span>
              </label>
              <ProposalScopeSelect value={scope} onChange={setScope} />
              <div className="flex flex-wrap items-center gap-3">
                <label className="text-sm">
                  <span className="mr-2 text-[var(--color-muted-foreground)]">
                    {t("civic.proposals.typeLabel")}
                  </span>
                  <select
                    value={proposalType}
                    onChange={(e) => setProposalType(e.target.value)}
                    className="h-10 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm"
                  >
                    <option value="Perpetual">{t("civic.proposals.typePerpetual")}</option>
                    <option value="Dated">{t("civic.proposals.typeDated")}</option>
                  </select>
                </label>
                {proposalType === "Dated" ? (
                  <label className="text-sm">
                    <span className="mr-2 text-[var(--color-muted-foreground)]">
                      {t("civic.proposals.endDateLabel")}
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
                  {t("civic.proposals.createCta")}
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>
      ) : null}

      {isAuthenticated ? (
        <div className="mt-6 flex flex-wrap items-center gap-3">
          <BrowsingScopeBar
            scope={browsingScope}
            onScopeChange={handleBrowsingScopeChange}
          />
          <select
            value={scopeMode}
            onChange={(e) =>
              handleScopeModeChange(e.target.value as ProposalScopeMode)
            }
            aria-label={t("civic.proposals.scopeAria")}
            className="h-10 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm"
          >
            <option value="Mine">{t("civic.proposals.scopeMine")}</option>
            <option value="SameLevel" disabled={!specificScope}>
              Ten sam poziom
            </option>
            <option value="All">{t("civic.proposals.scopeAll")}</option>
          </select>
        </div>
      ) : (
        <p className="mt-6 text-xs text-[var(--color-muted-foreground)]">
          {t("civic.proposals.scopeSignedOut")}
        </p>
      )}

      <form onSubmit={onSubmit} className="mt-6 flex max-w-xl flex-wrap gap-2">
        <Input
          value={draft}
          onChange={(e) => setDraft(e.target.value)}
          placeholder={t("civic.proposals.searchPlaceholder")}
          aria-label={t("civic.proposals.searchPlaceholder")}
          className="h-10 min-w-52 flex-1"
        />
        <Input
          value={draftTag}
          onChange={(e) => setDraftTag(e.target.value)}
          placeholder="Filtruj po etykiecie"
          aria-label="Filtruj po etykiecie"
          className="h-10 min-w-52 flex-1"
        />
        <Button type="submit" variant="secondary" className="h-10">
          <Search className="size-4" aria-hidden />
          {t("civic.proposals.searchCta")}
        </Button>
      </form>

      <p className="mt-4 text-xs text-[var(--color-muted-foreground)]">
        {t("civic.proposals.resultCount", { count: proposals.data?.totalCount ?? 0 })}
      </p>

      <div className="mt-4 grid gap-3 sm:grid-cols-2">
        {proposals.isLoading
          ? Array.from({ length: 4 }).map((_, i) => <Skeleton key={i} className="h-40 rounded-xl" />)
          : proposals.data?.items.length
            ? proposals.data.items.map((d) => (
                <Card key={d.id} className="h-full">
                  <CardContent className="flex h-full flex-col p-5">
                    <div className="flex items-center justify-between gap-2">
                      <span className="inline-flex items-center gap-1.5 rounded-full bg-[var(--color-primary-soft)] px-2 py-0.5 text-xs font-medium text-[var(--color-primary)]">
                        <ThumbsUp className="size-3" aria-hidden />
                        {t("civic.proposals.votes", { count: d.voteCount })}
                      </span>
                      <span className="text-xs text-[var(--color-muted-foreground)]">
                        {d.isOpen ? t("civic.proposals.open") : t("civic.proposals.closed")}
                      </span>
                    </div>
                    <h2 className="mt-3 font-display text-lg font-semibold tracking-tight">{d.title}</h2>
                    <p className="mt-1 line-clamp-3 text-sm text-[var(--color-muted-foreground)]">
                      {d.description}
                    </p>
                    {d.tags?.length ? (
                      <ul className="mt-2 flex flex-wrap gap-1" aria-label="Etykiety">
                        {d.tags.map((label) => (
                          <li
                            key={label}
                            className="rounded-full bg-[var(--color-primary-soft)] px-2 py-0.5 text-xs font-medium text-[var(--color-primary)]"
                          >
                            {label}
                          </li>
                        ))}
                      </ul>
                    ) : null}
                    <Link
                      to={`/postulaty/${d.id}`}
                      className="mt-auto inline-flex items-center gap-1 pt-4 text-xs font-medium text-[var(--color-primary)] hover:underline"
                    >
                      {t("civic.proposals.view")}
                      <ArrowRight className="size-3.5" aria-hidden />
                    </Link>
                  </CardContent>
                </Card>
              ))
            : (
              <p className="text-sm text-[var(--color-muted-foreground)]">{t("civic.proposals.empty")}</p>
            )}
      </div>

      {isAuthenticated ? (
        <section className="mt-10">
          <h2 className="font-display text-xl font-semibold">{t("civic.proposals.pendingTitle")}</h2>
          <p className="mt-1 max-w-2xl text-sm text-[var(--color-muted-foreground)]">
            {t("civic.proposals.pendingBody")}
          </p>
          <div className="mt-4 grid gap-3 sm:grid-cols-2">
            {pending.data?.items.length ? (
              pending.data.items.map((d) => (
                <Card key={d.id} className="h-full">
                  <CardContent className="flex h-full flex-col p-5">
                    <div className="flex items-center justify-between gap-2">
                      <span className="text-xs font-medium text-[var(--color-muted-foreground)]">
                        {d.scopeName} · {d.scopeLevel}
                      </span>
                      <span className="text-xs text-[var(--color-muted-foreground)]">
                        {t("civic.proposals.approvalProgress", {
                          weight: d.approvalWeight,
                          threshold: d.approvalThreshold,
                        })}
                      </span>
                    </div>
                    <h3 className="mt-2 font-display text-base font-semibold">{d.title}</h3>
                    <p className="mt-1 line-clamp-3 text-sm text-[var(--color-muted-foreground)]">
                      {d.description}
                    </p>
                    {d.tags?.length ? (
                      <ul className="mt-2 flex flex-wrap gap-1" aria-label="Etykiety">
                        {d.tags.map((label) => (
                          <li
                            key={label}
                            className="rounded-full bg-[var(--color-primary-soft)] px-2 py-0.5 text-xs font-medium text-[var(--color-primary)]"
                          >
                            {label}
                          </li>
                        ))}
                      </ul>
                    ) : null}
                    <div className="mt-auto flex flex-wrap gap-2 pt-4">
                      <Link
                        to={`/postulaty/${d.id}`}
                        className="inline-flex items-center text-xs font-medium text-[var(--color-primary)] hover:underline"
                      >
                        {t("civic.proposals.view")}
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
                            {t("civic.proposals.approve")}
                          </Button>
                          <Button
                            type="button"
                            size="sm"
                            variant="outline"
                            disabled={approval.isPending}
                            onClick={() => approval.mutate({ id: d.id, approve: false })}
                          >
                            <ThumbsDown className="size-3.5" aria-hidden />
                            {t("civic.proposals.disapprove")}
                          </Button>
                        </>
                      ) : null}
                    </div>
                  </CardContent>
                </Card>
              ))
            ) : (
              <p className="text-sm text-[var(--color-muted-foreground)]">
                {pending.isLoading ? "…" : t("civic.proposals.pendingEmpty")}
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
            {t("civic.proposals.previous")}
          </Button>
          <span className="text-xs text-[var(--color-muted-foreground)]">
            {t("civic.proposals.pageOf", { page, total: totalPages })}
          </span>
          <Button
            variant="outline"
            size="sm"
            disabled={page >= totalPages}
            onClick={() => update({ page: String(page + 1) })}
          >
            {t("civic.proposals.next")}
          </Button>
        </div>
      ) : null}
    </div>
  );
}
