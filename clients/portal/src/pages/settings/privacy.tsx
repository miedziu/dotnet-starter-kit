import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Download, Eye, Loader2, Trash2 } from "lucide-react";
import { toast } from "sonner";
import {
  cancelAccountErasure,
  exportMyData,
  getMyCivicProfile,
  requestAccountErasure,
  setVoteVisibilityDefaults,
} from "@/api/civic";
import { ApiRequestError } from "@/lib/api-client";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { Switch } from "@/components/ui/switch";
import { SettingsSection } from "@/pages/settings/settings-layout";
import { t } from "@/locales/pl";

const PROFILE_KEY = ["civic", "profile", "me"] as const;

function errorMessage(error: unknown): string {
  if (error instanceof ApiRequestError) {
    return error.problem?.detail ?? error.problem?.title ?? error.message;
  }
  return error instanceof Error ? error.message : t("settings.privacy.errorSave");
}

/**
 * Ustawienia → Prywatność: domyślna widoczność głosów na propozycje i na
 * kandydatów (ADR-0005/0006). Dotyczą wyłącznie przyszłych głosów; głosy
 * sentymentu są zawsze prywatne, a ich notatki publiczne bez autora.
 */
export function PrivacySettings() {
  const queryClient = useQueryClient();
  const profile = useQuery({ queryKey: PROFILE_KEY, queryFn: getMyCivicProfile });

  const [proposalPublic, setProposalPublic] = useState(false);
  const [candidatePublic, setCandidatePublic] = useState(false);

  // Seed from the fetched profile once it lands (adjust during render).
  const [seededFor, setSeededFor] = useState<string | null>(null);
  if (profile.data && seededFor !== profile.data.userId) {
    setSeededFor(profile.data.userId);
    setProposalPublic(profile.data.proposalVotesPublicByDefault);
    setCandidatePublic(profile.data.candidateVotesPublicByDefault);
  }

  const mutation = useMutation({
    mutationFn: setVoteVisibilityDefaults,
    onSuccess: (updated) => {
      queryClient.setQueryData(PROFILE_KEY, updated);
      toast.success(t("settings.privacy.toastSaved"));
    },
    onError: (error) => toast.error(errorMessage(error)),
  });

  const apply = (nextProposal: boolean, nextCandidate: boolean) => {
    setProposalPublic(nextProposal);
    setCandidatePublic(nextCandidate);
    mutation.mutate({
      proposalVotesPublicByDefault: nextProposal,
      candidateVotesPublicByDefault: nextCandidate,
    });
  };

  // Eksport i usunięcie konta (ADR-0008): oba wymagają ponownego hasła.
  const [exportPassword, setExportPassword] = useState("");
  const exportMutation = useMutation({
    mutationFn: exportMyData,
    onSuccess: (data) => {
      const blob = new Blob([JSON.stringify(data, null, 2)], { type: "application/json" });
      const url = URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = url;
      link.download = "moje-dane-1polska.json";
      link.click();
      URL.revokeObjectURL(url);
      setExportPassword("");
      toast.success(t("settings.privacy.toastExported"));
    },
    onError: (error) => toast.error(errorMessage(error)),
  });

  const [erasurePassword, setErasurePassword] = useState("");
  const [confirmDeletion, setConfirmDeletion] = useState(false);
  const [confirmVotesDeleted, setConfirmVotesDeleted] = useState(false);
  const [confirmIrreversible, setConfirmIrreversible] = useState(false);
  const erasureMutation = useMutation({
    mutationFn: requestAccountErasure,
    onSuccess: (updated) => {
      queryClient.setQueryData(PROFILE_KEY, updated);
      setErasurePassword("");
      setConfirmDeletion(false);
      setConfirmVotesDeleted(false);
      setConfirmIrreversible(false);
      toast.success(t("settings.privacy.toastErasureStarted"));
    },
    onError: (error) => toast.error(errorMessage(error)),
  });

  const cancelErasureMutation = useMutation({
    mutationFn: cancelAccountErasure,
    onSuccess: (updated) => {
      queryClient.setQueryData(PROFILE_KEY, updated);
      toast.success(t("settings.privacy.toastErasureCancelled"));
    },
    onError: (error) => toast.error(errorMessage(error)),
  });

  const erasureRequestedAt = profile.data?.deletionRequestedAtUtc ?? null;
  const erasureCompletesAt = erasureRequestedAt
    ? new Date(new Date(erasureRequestedAt).getTime() + 30 * 24 * 60 * 60 * 1000)
    : null;

  return (
    <div className="space-y-6 ">
      <SettingsSection
        title={t("settings.privacy.votesTitle")}
        icon={Eye}
        description={t("settings.privacy.votesDescription")}
      >
        {profile.isLoading ? (
          <div className="space-y-3">
            <Skeleton className="h-10 w-full" />
            <Skeleton className="h-10 w-full" />
          </div>
        ) : profile.isError ? (
          <div className="flex items-center justify-between gap-3">
            <p className="text-sm text-[var(--color-destructive)]">
              {errorMessage(profile.error)}
            </p>
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => void profile.refetch()}
            >
              {t("settings.privacy.retry")}
            </Button>
          </div>
        ) : (
          <div className="space-y-5">
            <div className="flex items-start justify-between gap-4">
              <div>
                <p className="text-sm font-medium">{t("settings.privacy.proposalVotesLabel")}</p>
                <p className="mt-0.5 text-xs text-[var(--color-muted-foreground)]">
                  {t("settings.privacy.proposalVotesHint")}
                </p>
              </div>
              <Switch
                aria-label={t("settings.privacy.proposalVotesAria")}
                checked={proposalPublic}
                disabled={mutation.isPending}
                onCheckedChange={(checked) => apply(checked, candidatePublic)}
              />
            </div>
            <div className="flex items-start justify-between gap-4 border-t border-[var(--color-border)] pt-5">
              <div>
                <p className="text-sm font-medium">{t("settings.privacy.candidateVotesLabel")}</p>
                <p className="mt-0.5 text-xs text-[var(--color-muted-foreground)]">
                  {t("settings.privacy.candidateVotesHint")}
                </p>
              </div>
              <Switch
                aria-label={t("settings.privacy.candidateVotesAria")}
                checked={candidatePublic}
                disabled={mutation.isPending}
                onCheckedChange={(checked) => apply(proposalPublic, checked)}
              />
            </div>
            {mutation.isPending && (
              <p className="flex items-center gap-2 text-xs text-[var(--color-muted-foreground)]">
                <Loader2 className="size-3.5 animate-spin" aria-hidden /> {t("settings.profile.saving")}
              </p>
            )}
          </div>
        )}
      </SettingsSection>

      <SettingsSection
        title={t("settings.privacy.sentimentTitle")}
        description={t("settings.privacy.sentimentDescription")}
      >
        <p className="text-sm text-[var(--color-muted-foreground)]">
          {t("settings.privacy.sentimentNote")}
        </p>
      </SettingsSection>

      <SettingsSection
        title={t("settings.privacy.exportTitle")}
        icon={Download}
        description={t("settings.privacy.exportDescription")}
      >
        <form
          className="flex flex-wrap items-end gap-2"
          onSubmit={(event) => {
            event.preventDefault();
            exportMutation.mutate(exportPassword);
          }}
        >
          <Input
            type="password"
            autoComplete="current-password"
            placeholder={t("settings.privacy.password")}
            value={exportPassword}
            onChange={(e) => setExportPassword(e.target.value)}
            required
            className="h-10 max-w-56"
            aria-label={t("settings.privacy.exportPasswordAria")}
          />
          <Button type="submit" disabled={exportMutation.isPending}>
            {exportMutation.isPending ? (
              <Loader2 className="size-4 animate-spin" aria-hidden />
            ) : (
              <Download className="size-4" aria-hidden />
            )}
            {t("settings.privacy.downloadExport")}
          </Button>
        </form>
      </SettingsSection>

      <SettingsSection
        title={t("settings.privacy.deleteTitle")}
        icon={Trash2}
        description={t("settings.privacy.deleteDescription")}
      >
        {erasureRequestedAt ? (
          <div className="space-y-3">
            <p className="text-sm leading-relaxed">
              {t("settings.privacy.erasureStarted", { requested: new Date(erasureRequestedAt).toLocaleDateString("pl-PL"), completes: erasureCompletesAt?.toLocaleDateString("pl-PL") ?? "" })}
            </p>
            <Button
              type="button"
              variant="outline"
              disabled={cancelErasureMutation.isPending}
              onClick={() => cancelErasureMutation.mutate(undefined)}
            >
              {cancelErasureMutation.isPending ? (
                <Loader2 className="size-4 animate-spin" aria-hidden />
              ) : null}
              {t("settings.privacy.cancelDeletion")}
            </Button>
          </div>
        ) : (
          <form
            className="space-y-3"
            onSubmit={(event) => {
              event.preventDefault();
              erasureMutation.mutate({
                password: erasurePassword,
                confirmDeletion,
                confirmVotesDeleted,
                confirmIrreversible,
              });
            }}
          >
            <Input
              type="password"
              autoComplete="current-password"
              placeholder={t("settings.privacy.password")}
              value={erasurePassword}
              onChange={(e) => setErasurePassword(e.target.value)}
              required
              className="h-10 max-w-56"
              aria-label={t("settings.privacy.deletePasswordAria")}
            />
            <label className="flex items-start gap-2 text-sm">
              <input
                type="checkbox"
                className="mt-0.5"
                checked={confirmDeletion}
                onChange={(e) => setConfirmDeletion(e.target.checked)}
                required
              />
              <span>{t("settings.privacy.confirmDeleteAccount")}</span>
            </label>
            <label className="flex items-start gap-2 text-sm">
              <input
                type="checkbox"
                className="mt-0.5"
                checked={confirmVotesDeleted}
                onChange={(e) => setConfirmVotesDeleted(e.target.checked)}
                required
              />
              <span>{t("settings.privacy.confirmVotesDeleted")}</span>
            </label>
            <label className="flex items-start gap-2 text-sm">
              <input
                type="checkbox"
                className="mt-0.5"
                checked={confirmIrreversible}
                onChange={(e) => setConfirmIrreversible(e.target.checked)}
                required
              />
              <span>{t("settings.privacy.confirmIrreversible")}</span>
            </label>
            <Button
              type="submit"
              variant="destructive"
              disabled={erasureMutation.isPending || !confirmDeletion || !confirmVotesDeleted || !confirmIrreversible}
            >
              {erasureMutation.isPending ? (
                <Loader2 className="size-4 animate-spin" aria-hidden />
              ) : (
                <Trash2 className="size-4" aria-hidden />
              )}
              {t("settings.privacy.startDeletion")}
            </Button>
          </form>
        )}
      </SettingsSection>
    </div>
  );
}
