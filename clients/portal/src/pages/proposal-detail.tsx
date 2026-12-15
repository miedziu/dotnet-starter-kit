import { useState } from "react";
import { Link, useLocation, useNavigate, useParams } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Check, Loader2, ThumbsDown, ThumbsUp } from "lucide-react";
import { toast } from "sonner";
import {
  changeProposalEndDate,
  closeProposal,
  getMyCivicProfile,
  getProposal,
  getProposalPublicVoters,
  hardDeleteProposal,
  reopenProposal,
  setProposalApproval,
  setProposalVote,
  softDeleteProposal,
  updateProposal,
  type ProposalDto,
} from "@/api/civic";
import { ApiRequestError } from "@/lib/api-client";
import { Input } from "@/components/ui/input";
import { useAuth } from "@/auth/use-auth";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { Switch } from "@/components/ui/switch";
import { MarkdownBody } from "@/components/civic/markdown-body";
import { t } from "@/locales/pl";

function parseTags(value: string): string[] {
  return value
    .split(",")
    .map((tag) => tag.trim())
    .filter(Boolean);
}

export function ProposalDetailPage() {
  const { proposalId = "" } = useParams();
  const location = useLocation();
  const navigate = useNavigate();
  const { isAuthenticated, user } = useAuth();
  const queryClient = useQueryClient();

  const applyProposal = (next: ProposalDto) => {
    queryClient.setQueryData<ProposalDto>(
      ["civic", "proposal", proposalId, user?.id ?? "anonymous"],
      next,
    );
    void queryClient.invalidateQueries({ queryKey: ["civic", "proposals"] });
  };
  const mutationError = (e: unknown) =>
    toast.error(
      e instanceof ApiRequestError
        ? (e.problem?.detail ?? e.problem?.title ?? e.message)
        : t("civic.proposal.moderationError"),
    );

  const approval = useMutation({
    mutationFn: (approve: boolean) => setProposalApproval(proposalId, approve),
    onSuccess: applyProposal,
    onError: mutationError,
  });
  const edit = useMutation({
    mutationFn: (input: {
      title: string;
      description: string;
      bodyMarkdown?: string | null;
      tags?: string[] | null;
    }) => updateProposal(proposalId, input),
    onSuccess: (next) => {
      toast.success(t("civic.proposal.saved"));
      applyProposal(next);
    },
    onError: mutationError,
  });
  const endDate = useMutation({
    mutationFn: (value: string) => changeProposalEndDate(proposalId, new Date(value).toISOString()),
    onSuccess: (next) => {
      toast.success(t("civic.proposal.endDateSaved"));
      applyProposal(next);
    },
    onError: mutationError,
  });
  const close = useMutation({
    mutationFn: () => closeProposal(proposalId),
    onSuccess: applyProposal,
    onError: mutationError,
  });
  const reopen = useMutation({
    mutationFn: () => reopenProposal(proposalId),
    onSuccess: applyProposal,
    onError: mutationError,
  });
  const softDelete = useMutation({
    mutationFn: () => softDeleteProposal(proposalId),
    onSuccess: () => {
      toast.success(t("civic.proposal.deleted"));
      void queryClient.invalidateQueries({ queryKey: ["civic", "proposals"] });
      navigate("/postulaty");
    },
    onError: mutationError,
  });
  const hardDelete = useMutation({
    mutationFn: () => hardDeleteProposal(proposalId),
    onSuccess: () => {
      toast.success(t("civic.proposal.deleted"));
      void queryClient.invalidateQueries({ queryKey: ["civic", "proposals"] });
      void queryClient.invalidateQueries({ queryKey: ["civic", "profile"] });
      navigate("/postulaty");
    },
    onError: mutationError,
  });
  const moderationBusy =
    approval.isPending || edit.isPending || endDate.isPending ||
    close.isPending || reopen.isPending || softDelete.isPending || hardDelete.isPending;

  const proposal = useQuery({
    // `hasVoted` is computed for the viewer, so identity belongs in the key.
    queryKey: ["civic", "proposal", proposalId, user?.id ?? "anonymous"],
    queryFn: () => getProposal(proposalId),
    enabled: Boolean(proposalId),
  });

  const profile = useQuery({
    queryKey: ["civic", "profile", "me"],
    queryFn: getMyCivicProfile,
    enabled: isAuthenticated,
  });

  const publicVoters = useQuery({
    queryKey: ["civic", "proposal", proposalId, "public-voters"],
    queryFn: () => getProposalPublicVoters(proposalId),
    enabled: Boolean(proposalId),
  });

  // Seed the public-vote switch once per proposal/viewer/voted state: the
  // server value when voted, otherwise the profile default (false until known).
  const [voteIsPublic, setVoteIsPublic] = useState(false);
  const [voteSeedKey, setVoteSeedKey] = useState<string | null>(null);
  const loadedProposal = proposal.data;
  const seedKey = loadedProposal
    ? `${proposalId}:${user?.id ?? "anonymous"}:${loadedProposal.hasVoted ? "voted" : "idle"}`
    : null;
  if (
    loadedProposal &&
    seedKey &&
    voteSeedKey !== seedKey &&
    !(!loadedProposal.hasVoted && isAuthenticated && profile.isLoading)
  ) {
    setVoteSeedKey(seedKey);
    setVoteIsPublic(
      loadedProposal.hasVoted
        ? loadedProposal.myVoteIsPublic
        : (profile.data?.proposalVotesPublicByDefault ?? false),
    );
  }

  const vote = useMutation({
    mutationFn: (input: { voted: boolean; isPublic: boolean }) =>
      setProposalVote(proposalId, input.voted, input.isPublic),
    onSuccess: (result) => {
      queryClient.setQueryData<ProposalDto>(
        ["civic", "proposal", proposalId, user?.id ?? "anonymous"],
        (current) =>
          current
            ? {
                ...current,
                voteCount: result.voteCount,
                hasVoted: result.hasVoted,
                myVoteIsPublic: result.isPublic,
              }
            : current,
      );
      void queryClient.invalidateQueries({
        queryKey: ["civic", "proposal", proposalId],
      });
      void queryClient.invalidateQueries({ queryKey: ["civic", "proposals"] });
    },
    onError: () => {
      // Revert a failed visibility toggle to the server-known value.
      const current = queryClient.getQueryData<ProposalDto>([
        "civic",
        "proposal",
        proposalId,
        user?.id ?? "anonymous",
      ]);
      if (current?.hasVoted) {
        setVoteIsPublic(current.myVoteIsPublic);
      }
    },
  });

  if (proposal.isLoading) {
    return (
      <div className="mx-auto w-full max-w-3xl space-y-4 px-4 py-12 md:px-6">
        <Skeleton className="h-8 w-40" />
        <Skeleton className="h-48 rounded-xl" />
      </div>
    );
  }

  if (proposal.isError || !proposal.data) {
    return (
      <div className="mx-auto w-full max-w-3xl px-4 py-16 md:px-6">
        <p className="text-sm text-[var(--color-muted-foreground)]">{t("civic.proposal.notFound")}</p>
        <Button asChild variant="outline" size="sm" className="mt-4">
          <Link to="/postulaty">{t("civic.proposal.back")}</Link>
        </Button>
      </div>
    );
  }

  const d = proposal.data;
  const signedOut = !isAuthenticated;

  return (
    <div className="mx-auto w-full max-w-3xl px-4 py-12 md:px-6">
      <Link
        to="/postulaty"
        className="inline-flex items-center gap-1.5 text-xs font-medium text-[var(--color-muted-foreground)] hover:text-[var(--color-foreground)]"
      >
        <ArrowLeft className="size-3.5" aria-hidden />
        {t("civic.proposal.back")}
      </Link>

      <Card className="mt-4">
        <CardContent className="p-6">
          <div className="flex flex-wrap items-center gap-2">
            <Badge variant="brand">
              <ThumbsUp className="mr-1 size-3" aria-hidden />
              {t("civic.proposals.votes", { count: d.voteCount })}
            </Badge>
            <Badge variant={d.isOpen ? "success" : "outline"}>
              {d.isOpen ? t("civic.proposals.open") : t("civic.proposals.closed")}
            </Badge>
            {!d.isPublished ? (
              <Badge variant="danger">{t("civic.proposal.pendingBadge")}</Badge>
            ) : null}
            <Badge variant="outline">
              {d.scopeName} · {d.scopeLevel} · {d.proposalType}
              {d.endDateUtc
                ? ` · ${new Intl.DateTimeFormat("pl-PL", { dateStyle: "medium" }).format(new Date(d.endDateUtc))}`
                : ""}
            </Badge>
          </div>

          <h1 className="mt-4 font-display text-2xl font-semibold tracking-tight">{d.title}</h1>
          <p className="mt-3 whitespace-pre-line text-sm leading-relaxed">{d.description}</p>

          {d.tags?.length ? (
            <ul className="mt-3 flex flex-wrap gap-1" aria-label="Etykiety">
              {d.tags.map((tag) => (
                <li
                  key={tag}
                  className="rounded-full bg-[var(--color-primary-soft)] px-2 py-0.5 text-xs font-medium text-[var(--color-primary)]"
                >
                  {tag}
                </li>
              ))}
            </ul>
          ) : null}

          {d.bodyMarkdown ? (
            <div className="mt-4">
              <MarkdownBody markdown={d.bodyMarkdown} />
            </div>
          ) : null}

          {!d.isPublished ? (
            <div className="mt-5 rounded-lg border border-[var(--color-border)] bg-[var(--color-muted)] p-4">
              <p className="text-sm font-medium">
                {t("civic.proposals.approvalProgress", {
                  weight: d.approvalWeight,
                  threshold: d.approvalThreshold,
                })}
              </p>
              <p className="mt-1 text-xs text-[var(--color-muted-foreground)]">
                {t("civic.proposals.pendingBody")}
              </p>
              {isAuthenticated && !d.isAuthor ? (
                <div className="mt-3 flex gap-2">
                  <Button
                    type="button"
                    size="sm"
                    disabled={moderationBusy}
                    onClick={() => approval.mutate(true)}
                  >
                    {approval.isPending ? <Loader2 className="size-4 animate-spin" aria-hidden /> : <ThumbsUp className="size-4" aria-hidden />}
                    {t("civic.proposals.approve")}
                  </Button>
                  <Button
                    type="button"
                    size="sm"
                    variant="outline"
                    disabled={moderationBusy}
                    onClick={() => approval.mutate(false)}
                  >
                    <ThumbsDown className="size-4" aria-hidden />
                    {t("civic.proposals.disapprove")}
                  </Button>
                </div>
              ) : null}
            </div>
          ) : null}

          {d.canEdit ? (
            <form
              className="mt-5 space-y-3 border-t border-[var(--color-border)] pt-5"
              onSubmit={(event) => {
                event.preventDefault();
                const form = new FormData(event.currentTarget);
                edit.mutate({
                  title: String(form.get("title") ?? "").trim(),
                  description: String(form.get("description") ?? "").trim(),
                  bodyMarkdown:
                    String(form.get("bodyMarkdown") ?? "").trim() || null,
                  tags: parseTags(String(form.get("tags") ?? "")),
                });
              }}
            >
              <h2 className="text-sm font-medium">{t("civic.proposal.editTitle")}</h2>
              <Input name="title" required maxLength={200} defaultValue={d.title} className="h-10" />
              <textarea
                name="description"
                required
                maxLength={4000}
                defaultValue={d.description}
                className="h-28 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm"
              />
              <label className="grid gap-1 text-sm">
                <span className="text-[var(--color-muted-foreground)]">
                  {t("civic.proposals.bodyLabel")}
                </span>
                <textarea
                  name="bodyMarkdown"
                  maxLength={20000}
                  defaultValue={d.bodyMarkdown ?? ""}
                  className="h-32 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm"
                />
              </label>
              <label className="grid gap-1 text-sm" htmlFor="proposal-edit-tags">
                <span className="text-[var(--color-muted-foreground)]">
                  {t("civic.proposals.tagsLabel")}
                </span>
                <Input
                  id="proposal-edit-tags"
                  name="tags"
                  defaultValue={(d.tags ?? []).join(", ")}
                  aria-label={t("civic.proposals.tagsLabel")}
                  className="h-10"
                />
                <span className="text-xs text-[var(--color-muted-foreground)]">
                  {t("civic.proposals.tagsPlaceholder")}
                </span>
              </label>
              <Button type="submit" size="sm" disabled={moderationBusy}>
                {edit.isPending ? <Loader2 className="size-4 animate-spin" aria-hidden /> : null}
                {t("civic.proposal.saveCta")}
              </Button>
            </form>
          ) : null}

          {d.canChangeEndDate ? (
            <form
              className="mt-5 flex flex-wrap items-end gap-2 border-t border-[var(--color-border)] pt-5"
              onSubmit={(event) => {
                event.preventDefault();
                const value = String(new FormData(event.currentTarget).get("endDate") ?? "");
                if (value) endDate.mutate(value);
              }}
            >
              <label className="text-sm">
                <span className="mb-1 block text-[var(--color-muted-foreground)]">
                  {t("civic.proposal.endDateTitle")}
                </span>
                <input
                  name="endDate"
                  type="datetime-local"
                  required
                  defaultValue={d.endDateUtc ? d.endDateUtc.slice(0, 16) : ""}
                  className="h-10 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm"
                />
              </label>
              <Button type="submit" size="sm" variant="outline" disabled={moderationBusy}>
                {t("civic.proposal.endDateSave")}
              </Button>
            </form>
          ) : null}

          {d.canSoftDelete || d.canHardDelete || d.canCloseReopen ? (
            <div className="mt-5 flex flex-wrap gap-2 border-t border-[var(--color-border)] pt-5">
              {d.canCloseReopen ? (
                d.isOpen ? (
                  <Button type="button" size="sm" variant="outline" disabled={moderationBusy} onClick={() => close.mutate()}>
                    {t("civic.proposal.closeCta")}
                  </Button>
                ) : (
                  <Button type="button" size="sm" variant="outline" disabled={moderationBusy} onClick={() => reopen.mutate()}>
                    {t("civic.proposal.reopenCta")}
                  </Button>
                )
              ) : null}
              {d.canSoftDelete ? (
                <Button
                  type="button"
                  size="sm"
                  variant="outline"
                  disabled={moderationBusy}
                  onClick={() => {
                    if (window.confirm(t("civic.proposal.softDeleteCta") + "?")) softDelete.mutate();
                  }}
                >
                  {t("civic.proposal.softDeleteCta")}
                </Button>
              ) : null}
              {d.canHardDelete ? (
                <Button
                  type="button"
                  size="sm"
                  variant="destructive"
                  disabled={moderationBusy}
                  onClick={() => {
                    if (window.confirm(t("civic.proposal.hardDeleteCta") + "? -10 reputation")) hardDelete.mutate();
                  }}
                >
                  {t("civic.proposal.hardDeleteCta")}
                </Button>
              ) : null}
            </div>
          ) : null}

          {isAuthenticated ? (
            <div className="mt-6 flex items-center justify-between gap-4 border-t border-[var(--color-border)] pt-5">
              <span className="text-sm font-medium">{t("civic.proposal.publicVote")}</span>
              <Switch
                aria-label={t("civic.proposal.publicVote")}
                checked={voteIsPublic}
                disabled={vote.isPending || !d.isOpen}
                onCheckedChange={(next) => {
                  setVoteIsPublic(next);
                  if (d.hasVoted) {
                    vote.mutate({ voted: true, isPublic: next });
                  }
                }}
              />
            </div>
          ) : null}

          <div className="mt-6 flex flex-col gap-2 border-t border-[var(--color-border)] pt-5 sm:flex-row sm:items-center sm:justify-between">
            <p className="text-xs text-[var(--color-muted-foreground)]">
              {signedOut ? t("civic.proposal.signInToVote") : t("civic.proposal.oneVote")}
            </p>

            {signedOut ? (
              <Button asChild>
                <Link to="/login" state={{ from: location }}>
                  <ThumbsUp className="size-4" aria-hidden />
                  {t("civic.proposal.signInCta")}
                </Link>
              </Button>
            ) : (
              <Button
                type="button"
                variant={d.hasVoted ? "outline" : "default"}
                disabled={vote.isPending || !d.isOpen}
                onClick={() =>
                  vote.mutate({ voted: !d.hasVoted, isPublic: voteIsPublic })
                }
              >
                {d.hasVoted ? (
                  <Check className="size-4" aria-hidden />
                ) : (
                  <ThumbsUp className="size-4" aria-hidden />
                )}
                {d.hasVoted ? t("civic.proposal.withdraw") : t("civic.proposal.vote")}
              </Button>
            )}
          </div>

          {vote.isError ? (
            <p role="alert" className="mt-3 text-xs text-[var(--color-destructive)]">
              {t("civic.proposal.voteError")}
            </p>
          ) : null}

          {publicVoters.data?.length ? (
            <div className="mt-5 border-t border-[var(--color-border)] pt-5">
              <h2 className="text-sm font-medium">{t("civic.proposal.publicVotesTitle")}</h2>
              <ul className="mt-2 flex flex-wrap gap-1.5">
                {publicVoters.data.map((voter, index) => (
                  <li
                    key={`${voter.userName ?? "uzytkownik"}-${index}`}
                    className="rounded-full bg-[var(--color-primary-soft)] px-2.5 py-1 text-xs font-medium text-[var(--color-primary)]"
                  >
                    {voter.userName ? (
                      <Link
                        to={`/uzytkownicy/${encodeURIComponent(voter.userName)}`}
                        className="text-[var(--color-primary)] hover:underline"
                      >
                        {voter.userName}
                      </Link>
                    ) : (
                      t("common.userFallback")
                    )}
                  </li>
                ))}
              </ul>
            </div>
          ) : null}
        </CardContent>
      </Card>
    </div>
  );
}
