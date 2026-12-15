import { Link, useParams } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { ArrowLeft, MapPin, ShieldCheck, ThumbsDown, ThumbsUp, UserRound } from "lucide-react";
import { getPublicUserProfile } from "@/api/civic";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { t } from "@/locales/pl";

function formatDate(value: string): string {
  return new Intl.DateTimeFormat("pl-PL", { dateStyle: "medium" }).format(new Date(value));
}

export function UserProfilePage() {
  const { userName = "" } = useParams();

  const profile = useQuery({
    queryKey: ["civic", "public-user", userName],
    queryFn: () => getPublicUserProfile(userName),
    enabled: Boolean(userName),
  });

  if (profile.isLoading) {
    return (
      <div className="mx-auto w-full max-w-3xl space-y-4 px-4 py-12 md:px-6">
        <Skeleton className="h-8 w-40" />
        <Skeleton className="h-48 rounded-xl" />
      </div>
    );
  }

  if (profile.isError || !profile.data) {
    return (
      <div className="mx-auto w-full max-w-3xl px-4 py-16 md:px-6">
        <p className="text-sm text-[var(--color-muted-foreground)]">{t("civic.publicProfile.notFound")}</p>
        <Button asChild variant="outline" size="sm" className="mt-4">
          <Link to="/kandydaci">{t("civic.publicProfile.back")}</Link>
        </Button>
      </div>
    );
  }

  const p = profile.data;
  const territory = [p.communeName, p.districtName, p.voivodeshipName].filter(Boolean).join(" · ");

  return (
    <div className="mx-auto w-full max-w-3xl px-4 py-12 md:px-6">
      <Link
        to="/kandydaci"
        className="inline-flex items-center gap-1.5 text-xs font-medium text-[var(--color-muted-foreground)] hover:text-[var(--color-foreground)]"
      >
        <ArrowLeft className="size-3.5" aria-hidden />
        {t("civic.publicProfile.back")}
      </Link>

      <Card className="mt-4">
        <CardContent className="p-6">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center">
            <span className="grid size-16 shrink-0 place-items-center overflow-hidden rounded-full bg-[var(--color-primary-soft)] text-[var(--color-primary)]">
              <UserRound className="size-7" aria-hidden />
            </span>
            <div className="min-w-0">
              <h1 className="font-display text-2xl font-semibold tracking-tight">
                {p.displayName ?? p.userName}
              </h1>
              <p className="mt-0.5 text-sm text-[var(--color-muted-foreground)]">@{p.userName}</p>
              <div className="mt-2 flex flex-wrap items-center gap-2">
                {p.isModerator ? (
                  <Badge variant="brand">
                    <ShieldCheck className="mr-1 size-3" aria-hidden />
                    {t("civic.publicProfile.moderator")}
                  </Badge>
                ) : null}
                <Badge variant="outline">
                  {t("civic.publicProfile.reputation")}: {p.reputation}
                </Badge>
                {p.electoralDistrictName ? (
                  <Badge variant="outline">
                    <MapPin className="mr-1 size-3" aria-hidden />
                    {p.electoralDistrictName}
                    {p.electoralDistrictCode ? ` (${p.electoralDistrictCode})` : ""}
                  </Badge>
                ) : null}
              </div>
            </div>
          </div>

          <div className="mt-6 grid gap-3 sm:grid-cols-2">
            <div className="rounded-lg border border-[var(--color-border)] p-3">
              <p className="text-xs uppercase tracking-wider text-[var(--color-muted-foreground)]">
                {t("civic.publicProfile.memberSince")}
              </p>
              <p className="mt-1 text-sm">{formatDate(p.createdAtUtc)}</p>
            </div>
            {p.registrationCompletedAtUtc ? (
              <div className="rounded-lg border border-[var(--color-border)] p-3">
                <p className="text-xs uppercase tracking-wider text-[var(--color-muted-foreground)]">
                  {t("civic.publicProfile.registrationCompleted")}
                </p>
                <p className="mt-1 text-sm">{formatDate(p.registrationCompletedAtUtc)}</p>
              </div>
            ) : null}
            {territory ? (
              <div className="rounded-lg border border-[var(--color-border)] p-3">
                <p className="text-xs uppercase tracking-wider text-[var(--color-muted-foreground)]">
                  {t("civic.publicProfile.territory")}
                </p>
                <p className="mt-1 text-sm">{territory}</p>
              </div>
            ) : null}
            {p.electoralDistrictName ? (
              <div className="rounded-lg border border-[var(--color-border)] p-3">
                <p className="text-xs uppercase tracking-wider text-[var(--color-muted-foreground)]">
                  {t("civic.publicProfile.electoralDistrict")}
                </p>
                <p className="mt-1 text-sm">
                  {p.electoralDistrictName}
                  {p.electoralDistrictCode ? ` (${p.electoralDistrictCode})` : ""}
                </p>
              </div>
            ) : null}
          </div>

          {p.candidateId && p.candidateName ? (
            <div className="mt-4 flex items-center justify-between gap-3 rounded-lg border border-[var(--color-border)] p-3">
              <p className="text-sm">
                <span className="text-[var(--color-muted-foreground)]">
                  {t("civic.publicProfile.candidate")}:{" "}
                </span>
                {p.candidateName}
              </p>
              <Button asChild variant="outline" size="sm">
                <Link to={`/kandydaci/${p.candidateId}`}>{t("civic.publicProfile.viewCandidate")}</Link>
              </Button>
            </div>
          ) : null}
        </CardContent>
      </Card>

      <Card className="mt-4">
        <CardContent className="p-6">
          <h2 className="font-display text-lg font-semibold">{t("civic.publicProfile.proposalVotesTitle")}</h2>
          <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">
            {t("civic.publicProfile.proposalVotesPublic")}: {p.proposalVotesPublic} ·{" "}
            {t("civic.publicProfile.proposalVotesPrivate")}: {p.proposalVotesPrivate} ·{" "}
            {t("civic.publicProfile.proposalVotesTotal")}: {p.proposalVotesTotal}
          </p>
          {p.proposalVotes && p.proposalVotes.length > 0 ? (
            <ul className="mt-4 space-y-2">
              {p.proposalVotes.map((vote) => (
                <li
                  key={vote.proposalId}
                  className="flex items-center justify-between gap-3 rounded-lg border border-[var(--color-border)] p-3 text-sm"
                >
                  <Link
                    to={`/postulaty/${vote.proposalId}`}
                    className="font-medium text-[var(--color-primary)] hover:underline"
                  >
                    {vote.title}
                  </Link>
                  <span className="shrink-0 text-xs text-[var(--color-muted-foreground)]">
                    {vote.scopeLevel} · {formatDate(vote.createdAtUtc)}
                  </span>
                </li>
              ))}
            </ul>
          ) : (
            <p className="mt-3 text-sm text-[var(--color-muted-foreground)]">
              {t("civic.publicProfile.noPublicProposalVotes")}
            </p>
          )}
        </CardContent>
      </Card>

      <Card className="mt-4">
        <CardContent className="p-6">
          <h2 className="font-display text-lg font-semibold">{t("civic.publicProfile.candidateVotesTitle")}</h2>
          <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">
            {t("civic.publicProfile.candidateVotesPublic")}: {p.candidateVotesPublic} ·{" "}
            {t("civic.publicProfile.candidateVotesPrivate")}: {p.candidateVotesPrivate} ·{" "}
            {t("civic.publicProfile.candidateVotesTotal")}: {p.candidateVotesTotal}
          </p>
          {p.candidateVotes && p.candidateVotes.length > 0 ? (
            <ul className="mt-4 space-y-2">
              {p.candidateVotes.map((vote) => (
                <li
                  key={`${vote.candidateId}-${vote.electionId}`}
                  className="flex items-center justify-between gap-3 rounded-lg border border-[var(--color-border)] p-3 text-sm"
                >
                  <Link
                    to={`/kandydaci/${vote.candidateId}`}
                    className="font-medium text-[var(--color-primary)] hover:underline"
                  >
                    {vote.candidateName}
                  </Link>
                  <span className="shrink-0 text-xs text-[var(--color-muted-foreground)]">
                    {t("civic.publicProfile.points", { points: vote.points })}
                    {!vote.isCounted ? ` · ${t("civic.publicProfile.voteNotCounted")}` : ""} ·{" "}
                    {formatDate(vote.createdAtUtc)}
                  </span>
                </li>
              ))}
            </ul>
          ) : (
            <p className="mt-3 text-sm text-[var(--color-muted-foreground)]">
              {t("civic.publicProfile.noPublicCandidateVotes")}
            </p>
          )}
          <p className="mt-4 text-xs text-[var(--color-muted-foreground)]">
            {t("civic.publicProfile.votesHint")}
          </p>
        </CardContent>
      </Card>

      <Card className="mt-4">
        <CardContent className="p-6">
          <h2 className="font-display text-lg font-semibold">{t("civic.publicProfile.sentimentTitle")}</h2>
          <p className="mt-2 flex flex-wrap items-center gap-3 text-sm">
            <span className="inline-flex items-center gap-1.5">
              <ThumbsUp className="size-4" aria-hidden />
              {t("civic.publicProfile.sentimentLikes")}: {p.sentimentLikes}
            </span>
            <span aria-hidden>·</span>
            <span className="inline-flex items-center gap-1.5">
              <ThumbsDown className="size-4" aria-hidden />
              {t("civic.publicProfile.sentimentDislikes")}: {p.sentimentDislikes}
            </span>
          </p>
          <p className="mt-3 text-xs text-[var(--color-muted-foreground)]">
            {t("civic.publicProfile.sentimentHint")}
          </p>
        </CardContent>
      </Card>
    </div>
  );
}
