import { Link } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Coins, Loader2, Users } from "lucide-react";
import { toast } from "sonner";
import {
  castCandidateVote,
  getMyPoints,
  getCandidateSupport,
  withdrawCandidateVote,
} from "@/api/civic";
import { useAuth } from "@/auth/use-auth";
import { ApiRequestError } from "@/lib/api-client";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { t } from "@/locales/pl";

function message(error: unknown, fallback: string): string {
  if (error instanceof ApiRequestError) {
    return error.problem?.detail ?? error.problem?.title ?? error.message;
  }
  return fallback;
}

export function CandidateSupportCard({ candidateId }: { candidateId: string }) {
  const { isAuthenticated, user } = useAuth();
  const queryClient = useQueryClient();

  const support = useQuery({
    // `myContribution` depends on the viewer, so identity belongs in the key.
    queryKey: ["civic", "support", candidateId, user?.id ?? "anonymous"],
    queryFn: () => getCandidateSupport(candidateId),
    enabled: Boolean(candidateId),
  });

  const points = useQuery({
    queryKey: ["civic", "points", "me"],
    queryFn: getMyPoints,
    enabled: isAuthenticated,
  });

  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: ["civic", "points"] });
    void queryClient.invalidateQueries({ queryKey: ["civic", "support"] });
  };

  const cast = useMutation({
    mutationFn: () => castCandidateVote(candidateId),
    onSuccess: () => {
      toast.success(t("civic.points.supportSaved"));
      invalidate();
    },
    onError: (e) => toast.error(message(e, t("civic.points.supportError"))),
  });

  const withdraw = useMutation({
    mutationFn: () => withdrawCandidateVote(),
    onSuccess: () => {
      toast.success(t("civic.points.withdrawn"));
      invalidate();
    },
    onError: (e) => toast.error(message(e, t("civic.points.withdrawError"))),
  });

  const supporting = points.data?.candidateId === candidateId;
  const balance = points.data?.balance ?? 0;
  const busy = cast.isPending || withdraw.isPending;

  return (
    <Card>
      <CardContent className="p-6">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h2 className="font-display text-lg font-semibold tracking-tight">
            {t("civic.points.supportTitle")}
          </h2>
          <Badge variant="brand">
            <Coins className="mr-1 size-3" aria-hidden />
            {t("civic.points.totalPoints", { points: support.data?.totalPoints ?? 0 })}
          </Badge>
        </div>

        <p className="mt-1 flex items-center gap-1.5 text-xs text-[var(--color-muted-foreground)]">
          <Users className="size-3.5" aria-hidden />
          {t("civic.points.voters", { count: support.data?.voterCount ?? 0 })}
          {support.data ? ` · ${t("civic.points.yourContribution", { points: support.data.myContribution })}` : null}
        </p>

        <p className="mt-3 text-sm text-[var(--color-muted-foreground)]">
          {t("civic.points.supportBody")}
        </p>

        {support.data?.publicVoters && support.data.publicVoters.length > 0 ? (
          <div className="mt-4">
            <h3 className="text-sm font-medium">Publiczne poparcie</h3>
            <ul className="mt-2 space-y-1.5">
              {support.data.publicVoters.map((voter, index) => (
                <li
                  key={`${voter.userName ?? "uzytkownik"}-${index}`}
                  className="flex items-center justify-between gap-2 text-sm"
                >
                  {voter.userName ? (
                    <Link
                      to={`/uzytkownicy/${encodeURIComponent(voter.userName)}`}
                      className="text-[var(--color-primary)] hover:underline"
                    >
                      {voter.userName}
                    </Link>
                  ) : (
                    <span>{t("common.userFallback")}</span>
                  )}
                  <span className="tabular-nums text-[var(--color-muted-foreground)]">
                    {voter.points} pkt
                  </span>
                </li>
              ))}
            </ul>
          </div>
        ) : null}

        {isAuthenticated ? (
          supporting ? (
            <div className="mt-4 flex flex-wrap items-center gap-2">
              <p className="text-sm font-medium">{t("civic.points.youSupport")}</p>
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={busy}
                onClick={() => withdraw.mutate()}
              >
                {busy ? <Loader2 className="size-4 animate-spin" aria-hidden /> : null}
                {t("civic.points.withdraw")}
              </Button>
            </div>
          ) : (
            <Button
              type="button"
              className="mt-4"
              size="sm"
              disabled={busy || balance <= 0}
              onClick={() => cast.mutate()}
            >
              {busy ? (
                <Loader2 className="size-4 animate-spin" aria-hidden />
              ) : (
                <Coins className="size-4" aria-hidden />
              )}
              {balance > 0
                ? t("civic.points.supportWith", { points: balance })
                : t("civic.points.noBalance")}
            </Button>
          )
        ) : (
          <p className="mt-4 text-xs text-[var(--color-muted-foreground)]">
            {t("civic.points.signInToSupport")}
          </p>
        )}
      </CardContent>
    </Card>
  );
}
