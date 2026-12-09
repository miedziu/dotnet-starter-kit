import { Link, useLocation, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Check, ThumbsUp } from "lucide-react";
import { getProposal, setProposalVote, type ProposalDto } from "@/api/civic";
import { useAuth } from "@/auth/use-auth";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";

export function ProposalDetailPage() {
  const { t } = useTranslation("civic");
  const { proposalId = "" } = useParams();
  const location = useLocation();
  const { isAuthenticated, user } = useAuth();
  const queryClient = useQueryClient();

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
          </div>

          <h1 className="mt-4 font-display text-2xl font-semibold tracking-tight">{d.title}</h1>
          <p className="mt-3 whitespace-pre-line text-sm leading-relaxed">{d.description}</p>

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
