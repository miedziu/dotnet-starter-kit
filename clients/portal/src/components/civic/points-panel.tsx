import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Coins, Gift, Link2, Minus, Plus, Share2, Vote } from "lucide-react";
import { toast } from "sonner";
import {
  castCandidateVote,
  castReferralValueVote,
  getMyCivicProfile,
  getMyPoints,
  withdrawCandidateVote,
} from "@/api/civic";
import { ApiRequestError } from "@/lib/api-client";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Switch } from "@/components/ui/switch";
import { SettingsSection } from "@/pages/settings/settings-layout";
import {
  checkReferralHighlight,
  decrementReferralHighlight,
  getReferralUsernames,
} from "@/hooks/use-referral";

const MIN_VALUE = 10;
const MAX_VALUE = 20;

function message(error: unknown, fallback: string): string {
  if (error instanceof ApiRequestError) {
    return error.problem?.detail ?? error.problem?.title ?? error.message;
  }
  return fallback;
}

export function PointsPanel() {
  const { t } = useTranslation("civic");
  const queryClient = useQueryClient();
  const [proposed, setProposed] = useState<number | null>(null);
  const sectionRef = useRef<HTMLElement>(null);

  // Show the referred-by highlight toast when arriving here with a pending
  // counter (set on registration completion): name the last referrer user captured
  // in this browser, scroll here, ring for 5s, and count down one per mount.
  const hasReferralHighlight = checkReferralHighlight();
  const [highlighted, setHighlighted] = useState(hasReferralHighlight);
  const highlightHandledRef = useRef(false);
  useEffect(() => {
    if (!hasReferralHighlight || highlightHandledRef.current) return;
    highlightHandledRef.current = true;

    const usernames = getReferralUsernames();
    if (usernames.length > 0) {
      toast.success(
        t("points.referredByWelcome", { name: usernames[usernames.length - 1] }),
      );
    }
    sectionRef.current?.scrollIntoView({ behavior: "smooth", block: "center" });
    const timer = setTimeout(() => setHighlighted(false), 5000);
    decrementReferralHighlight();
    return () => clearTimeout(timer);
  }, [hasReferralHighlight, t]);

  const points = useQuery({ queryKey: ["civic", "points", "me"], queryFn: getMyPoints });
  const profile = useQuery({ queryKey: ["civic", "profile", "me"], queryFn: getMyCivicProfile });

  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ["civic", "points"] });
  };

  const referralVote = useMutation({
    mutationFn: (value: number) => castReferralValueVote(value),
    onSuccess: () => {
      toast.success(t("points.referralVoteSaved"));
      refresh();
    },
    onError: (e) => toast.error(message(e, t("points.referralVoteError"))),
  });

  const withdraw = useMutation({
    mutationFn: () => withdrawCandidateVote(),
    onSuccess: () => {
      toast.success(t("points.withdrawn"));
      refresh();
    },
    onError: (e) => toast.error(message(e, t("points.withdrawError"))),
  });

  const candidateVisibility = useMutation({
    mutationFn: (arg: { candidateId: string; isPublic: boolean }) =>
      castCandidateVote(arg.candidateId, arg.isPublic),
    onSuccess: () => {
      toast.success("Zapisano");
      refresh();
    },
    onError: (e) => toast.error(message(e, t("points.supportError"))),
  });

  const data = points.data;
  const candidateId = data?.candidateId ?? null;
  const value = proposed ?? data?.myReferralVote ?? MIN_VALUE;
  const referralLink =
    typeof window !== "undefined" && profile.data?.userName
      ? `${window.location.origin}/r/${profile.data.userName}`
      : "";

  const copyReferralLink = async () => {
    try {
      await navigator.clipboard.writeText(referralLink);
      toast.success(t("points.copied"));
    } catch {
      toast.error(t("points.copyError"));
    }
  };

  const shareReferralLink = async () => {
    if (navigator.share) {
      try {
        await navigator.share({
          title: t("points.referralShareTitle"),
          text: t("points.referralShareText"),
          url: referralLink,
        });
      } catch {
        // User cancelled or share failed — fall back to copy.
        await copyReferralLink();
      }
    } else {
      await copyReferralLink();
    }
  };

  const stepValue = (delta: number) => {
    setProposed(Math.min(MAX_VALUE, Math.max(MIN_VALUE, value + delta)));
  };

  return (
    <>
      <SettingsSection
        ref={sectionRef}
        title={t("points.title")}
        icon={Coins}
        description={t("points.description")}
        className={highlighted ? "ring-2 ring-primary" : undefined}
      >
        <div className="grid gap-3 sm:grid-cols-3">
          <Stat label={t("points.balance")} value={data ? String(data.balance) : "—"} />
          <Stat label={t("points.basePoints")} value={data ? String(data.basePoints) : "—"} />
          <Stat label={t("points.referrals")} value={data ? String(data.referralCount) : "—"} />
          <Stat
            label={t("points.referralValue")}
            value={data ? String(data.referralPointValue) : "—"}
          />
          <Stat
            label={t("points.reputation")}
            value={profile.data ? String(profile.data.reputation) : "—"}
          />
        </div>

        <div className="mt-4 rounded-lg border border-[var(--color-border)] p-4">
          <div className="flex items-center gap-2">
            <Vote className="size-4 text-[var(--color-muted-foreground)]" aria-hidden />
            <p className="text-sm font-medium">{t("points.voteTitle")}</p>
          </div>
          <p className="mt-1 text-xs text-[var(--color-muted-foreground)]">
            {data
              ? t("points.voteBody", {
                  count: data.referralVoteCount,
                  value: data.referralPointValue,
                })
              : t("points.voteBodyLoading")}
          </p>

          <div className="mt-3 flex flex-wrap items-center gap-2">
            <Button
              type="button"
              variant="outline"
              size="icon"
              aria-label={t("points.decrease")}
              disabled={value <= MIN_VALUE}
              onClick={() => stepValue(-1)}
            >
              <Minus className="size-4" aria-hidden />
            </Button>
            <span className="min-w-10 text-center text-lg font-semibold tabular-nums">{value}</span>
            <Button
              type="button"
              variant="outline"
              size="icon"
              aria-label={t("points.increase")}
              disabled={value >= MAX_VALUE}
              onClick={() => stepValue(1)}
            >
              <Plus className="size-4" aria-hidden />
            </Button>
            <Button
              type="button"
              size="sm"
              disabled={referralVote.isPending || data?.myReferralVote === value}
              onClick={() => referralVote.mutate(value)}
            >
              {referralVote.isPending ? t("points.saving") : t("points.castVote")}
            </Button>
            {data?.myReferralVote != null ? (
              <span className="text-xs text-[var(--color-muted-foreground)]">
                {t("points.yourVote", { value: data.myReferralVote })}
              </span>
            ) : null}
          </div>
        </div>

        <div className="mt-4 rounded-lg border border-[var(--color-border)] p-4">
          <div className="flex items-center gap-2">
            <Gift className="size-4 text-[var(--color-muted-foreground)]" aria-hidden />
            <p className="text-sm font-medium">{t("points.referralLinkTitle")}</p>
          </div>
          <p className="mt-1 text-xs text-[var(--color-muted-foreground)]">
            {t("points.referralLinkBody")}
          </p>
          <div className="mt-2 flex gap-2">
            <Input
              readOnly
              value={referralLink || "—"}
              aria-label={t("points.referralLinkTitle")}
              className={`h-10 font-mono text-xs ${
                highlighted ? "border-primary bg-primary/10" : ""
              }`}
              onFocus={(event) => event.currentTarget.select()}
            />
          </div>
          {referralLink ? (
            <div className="mt-2 flex gap-2">
              <Button
                type="button"
                variant={highlighted ? "default" : "outline"}
                size="sm"
                className={highlighted ? "bg-primary text-primary-foreground" : undefined}
                onClick={() => void copyReferralLink()}
              >
                <Link2 className="size-4" aria-hidden />
                {t("points.copy")}
              </Button>
              <Button
                type="button"
                variant={highlighted ? "default" : "outline"}
                size="sm"
                className={highlighted ? "bg-primary text-primary-foreground" : undefined}
                onClick={() => void shareReferralLink()}
              >
                <Share2 className="size-4" aria-hidden />
                {t("points.share")}
              </Button>
            </div>
          ) : null}
        </div>

        <div className="mt-4 rounded-lg border border-[var(--color-border)] p-4">
          <p className="text-sm font-medium">{t("points.candidateTitle")}</p>
          {data?.candidateId ? (
            <div>
              <div className="mt-2 flex flex-wrap items-center justify-between gap-2">
                <p className="text-sm">
                  {data.candidateVoteReleased
                    ? t("points.candidateReleased", { name: data.candidateName ?? "" })
                    : t("points.supporting", { name: data.candidateName ?? "" })}
                </p>
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  disabled={withdraw.isPending}
                  onClick={() => withdraw.mutate()}
                >
                  {withdraw.isPending ? t("points.saving") : t("points.withdraw")}
                </Button>
              </div>
              <div className="mt-3 flex items-center justify-between gap-3">
                <span className="text-sm" id="candidate-vote-public-label">
                  Publiczny głos punktowy
                </span>
                <Switch
                  checked={data.candidateVoteIsPublic}
                  disabled={candidateVisibility.isPending}
                  aria-labelledby="candidate-vote-public-label"
                  onCheckedChange={(checked) => {
                    if (candidateId) {
                      candidateVisibility.mutate({ candidateId, isPublic: checked });
                    }
                  }}
                />
              </div>
            </div>
          ) : (
            <p className="mt-1 text-xs text-[var(--color-muted-foreground)]">
              {t("points.noCandidate")}
            </p>
          )}
        </div>

        <p className="mt-3 text-[11px] text-[var(--color-muted-foreground)]">
          {t("points.note")}
        </p>
      </SettingsSection>
    </>
  );
}

function Stat({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-lg border border-[var(--color-border)] p-3">
      <p className="text-[11px] uppercase tracking-wider text-[var(--color-muted-foreground)]">
        {label}
      </p>
      <p className="mt-1 text-xl font-semibold tabular-nums">{value}</p>
    </div>
  );
}
