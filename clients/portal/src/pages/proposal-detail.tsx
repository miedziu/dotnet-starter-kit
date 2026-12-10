import { Link, useLocation, useNavigate, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Check, Loader2, ThumbsDown, ThumbsUp } from "lucide-react";
import { toast } from "sonner";
import {
  changeProposalEndDate,
  closeProposal,
  getProposal,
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

export function ProposalDetailPage() {
  const { t } = useTranslation("civic");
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
        : t("proposal.moderationError"),
    );

  const approval = useMutation({
    mutationFn: (approve: boolean) => setProposalApproval(proposalId, approve),
    onSuccess: applyProposal,
    onError: mutationError,
  });
  const edit = useMutation({
    mutationFn: (input: { title: string; description: string }) =>
      updateProposal(proposalId, input),
    onSuccess: (next) => {
      toast.success(t("proposal.saved"));
      applyProposal(next);
    },
    onError: mutationError,
  });
  const endDate = useMutation({
    mutationFn: (value: string) => changeProposalEndDate(proposalId, new Date(value).toISOString()),
    onSuccess: (next) => {
      toast.success(t("proposal.endDateSaved"));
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
      toast.success(t("proposal.deleted"));
      void queryClient.invalidateQueries({ queryKey: ["civic", "proposals"] });
      navigate("/proposals");
    },
    onError: mutationError,
  });
  const hardDelete = useMutation({
    mutationFn: () => hardDeleteProposal(proposalId),
    onSuccess: () => {
      toast.success(t("proposal.deleted"));
      void queryClient.invalidateQueries({ queryKey: ["civic", "proposals"] });
      void queryClient.invalidateQueries({ queryKey: ["civic", "profile"] });
      navigate("/proposals");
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

  const vote = useMutation({
    mutationFn: (voted: boolean) => setProposalVote(proposalId, voted),
    onSuccess: (result) => {
      queryClient.setQueryData<ProposalDto>(["civic", "proposal", proposalId, user?.id ?? "anonymous"], (current) =>
        current
          ? { ...current, voteCount: result.voteCount, hasVoted: result.hasVoted }
          : current,
      );
      void queryClient.invalidateQueries({ queryKey: ["civic", "proposals"] });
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
        <p className="text-sm text-[var(--color-muted-foreground)]">{t("proposal.notFound")}</p>
        <Button asChild variant="outline" size="sm" className="mt-4">
          <Link to="/proposals">{t("proposal.back")}</Link>
        </Button>
      </div>
    );
  }

  const d = proposal.data;
  const signedOut = !isAuthenticated;

  return (
    <div className="mx-auto w-full max-w-3xl px-4 py-12 md:px-6">
      <Link
        to="/proposals"
        className="inline-flex items-center gap-1.5 text-xs font-medium text-[var(--color-muted-foreground)] hover:text-[var(--color-foreground)]"
      >
        <ArrowLeft className="size-3.5" aria-hidden />
        {t("proposal.back")}
      </Link>

      <Card className="mt-4">
        <CardContent className="p-6">
          <div className="flex flex-wrap items-center gap-2">
            <Badge variant="brand">
              <ThumbsUp className="mr-1 size-3" aria-hidden />
              {t("proposals.votes", { count: d.voteCount })}
            </Badge>
            <Badge variant={d.isOpen ? "success" : "outline"}>
              {d.isOpen ? t("proposals.open") : t("proposals.closed")}
            </Badge>
            {!d.isPublished ? (
              <Badge variant="danger">{t("proposal.pendingBadge")}</Badge>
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

          {!d.isPublished ? (
            <div className="mt-5 rounded-lg border border-[var(--color-border)] bg-[var(--color-muted)] p-4">
              <p className="text-sm font-medium">
                {t("proposals.approvalProgress", {
                  weight: d.approvalWeight,
                  threshold: d.approvalThreshold,
                })}
              </p>
              <p className="mt-1 text-xs text-[var(--color-muted-foreground)]">
                {t("proposals.pendingBody")}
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
                    {t("proposals.approve")}
                  </Button>
                  <Button
                    type="button"
                    size="sm"
                    variant="outline"
                    disabled={moderationBusy}
                    onClick={() => approval.mutate(false)}
                  >
                    <ThumbsDown className="size-4" aria-hidden />
                    {t("proposals.disapprove")}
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
                });
              }}
            >
              <h2 className="text-sm font-medium">{t("proposal.editTitle")}</h2>
              <Input name="title" required maxLength={200} defaultValue={d.title} className="h-10" />
              <textarea
                name="description"
                required
                maxLength={4000}
                defaultValue={d.description}
                className="h-28 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm"
              />
              <Button type="submit" size="sm" disabled={moderationBusy}>
                {edit.isPending ? <Loader2 className="size-4 animate-spin" aria-hidden /> : null}
                {t("proposal.saveCta")}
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
                  {t("proposal.endDateTitle")}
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
                {t("proposal.endDateSave")}
              </Button>
            </form>
          ) : null}

          {d.canSoftDelete || d.canHardDelete || d.canCloseReopen ? (
            <div className="mt-5 flex flex-wrap gap-2 border-t border-[var(--color-border)] pt-5">
              {d.canCloseReopen ? (
                d.isOpen ? (
                  <Button type="button" size="sm" variant="outline" disabled={moderationBusy} onClick={() => close.mutate()}>
                    {t("proposal.closeCta")}
                  </Button>
                ) : (
                  <Button type="button" size="sm" variant="outline" disabled={moderationBusy} onClick={() => reopen.mutate()}>
                    {t("proposal.reopenCta")}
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
                    if (window.confirm(t("proposal.softDeleteCta") + "?")) softDelete.mutate();
                  }}
                >
                  {t("proposal.softDeleteCta")}
                </Button>
              ) : null}
              {d.canHardDelete ? (
                <Button
                  type="button"
                  size="sm"
                  variant="destructive"
                  disabled={moderationBusy}
                  onClick={() => {
                    if (window.confirm(t("proposal.hardDeleteCta") + "? -10 reputation")) hardDelete.mutate();
                  }}
                >
                  {t("proposal.hardDeleteCta")}
                </Button>
              ) : null}
            </div>
          ) : null}

          <div className="mt-6 flex flex-col gap-2 border-t border-[var(--color-border)] pt-5 sm:flex-row sm:items-center sm:justify-between">
            <p className="text-xs text-[var(--color-muted-foreground)]">
              {signedOut ? t("proposal.signInToVote") : t("proposal.oneVote")}
            </p>

            {signedOut ? (
              <Button asChild>
                <Link to="/login" state={{ from: location }}>
                  <ThumbsUp className="size-4" aria-hidden />
                  {t("proposal.signInCta")}
                </Link>
              </Button>
            ) : (
              <Button
                type="button"
                variant={d.hasVoted ? "outline" : "default"}
                disabled={vote.isPending || !d.isOpen}
                onClick={() => vote.mutate(!d.hasVoted)}
              >
                {d.hasVoted ? (
                  <Check className="size-4" aria-hidden />
                ) : (
                  <ThumbsUp className="size-4" aria-hidden />
                )}
                {d.hasVoted ? t("proposal.withdraw") : t("proposal.vote")}
              </Button>
            )}
          </div>

          {vote.isError ? (
            <p role="alert" className="mt-3 text-xs text-[var(--color-destructive)]">
              {t("proposal.voteError")}
            </p>
          ) : null}
        </CardContent>
      </Card>
    </div>
  );
}
