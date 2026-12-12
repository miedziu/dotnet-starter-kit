import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Eye, Loader2 } from "lucide-react";
import { toast } from "sonner";
import {
  getMyCivicProfile,
  setVoteVisibilityDefaults,
} from "@/api/civic";
import { ApiRequestError } from "@/lib/api-client";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { Switch } from "@/components/ui/switch";
import { SettingsSection } from "@/pages/settings/settings-layout";

const PROFILE_KEY = ["civic", "profile", "me"] as const;

function errorMessage(error: unknown): string {
  if (error instanceof ApiRequestError) {
    return error.problem?.detail ?? error.problem?.title ?? error.message;
  }
  return error instanceof Error ? error.message : "Nie udało się zapisać ustawień.";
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
      toast.success("Zapisano ustawienia prywatności głosów.");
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

  return (
    <div className="space-y-6 fsh-enter">
      <SettingsSection
        title="Widoczność głosów"
        icon={Eye}
        description="Wybierz, czy Twoje przyszłe głosy mają być domyślnie pokazywane publicznie z Twoją nazwą, czy liczone tylko w wynikach zbiorczych. Pojedynczy głos da się zawsze zmienić przy propozycji lub kandydacie."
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
              Spróbuj ponownie
            </Button>
          </div>
        ) : (
          <div className="space-y-5">
            <div className="flex items-start justify-between gap-4">
              <div>
                <p className="text-sm font-medium">Głosy na propozycje</p>
                <p className="mt-0.5 text-xs text-[var(--color-muted-foreground)]">
                  Domyślnie prywatne. Włącz, aby Twoje poparcie propozycji było
                  publicznie podpisane Twoją nazwą.
                </p>
              </div>
              <Switch
                aria-label="Domyślnie publiczne głosy na propozycje"
                checked={proposalPublic}
                disabled={mutation.isPending}
                onCheckedChange={(checked) => apply(checked, candidatePublic)}
              />
            </div>
            <div className="flex items-start justify-between gap-4 border-t border-[var(--color-border)] pt-5">
              <div>
                <p className="text-sm font-medium">Głosy punktowe na kandydatów</p>
                <p className="mt-0.5 text-xs text-[var(--color-muted-foreground)]">
                  Domyślnie prywatne. Włącz, aby oddane punkty były publicznie
                  podpisane Twoją nazwą.
                </p>
              </div>
              <Switch
                aria-label="Domyślnie publiczne głosy na kandydatów"
                checked={candidatePublic}
                disabled={mutation.isPending}
                onCheckedChange={(checked) => apply(proposalPublic, checked)}
              />
            </div>
            {mutation.isPending && (
              <p className="flex items-center gap-2 text-xs text-[var(--color-muted-foreground)]">
                <Loader2 className="size-3.5 animate-spin" aria-hidden /> Zapisywanie…
              </p>
            )}
          </div>
        )}
      </SettingsSection>

      <SettingsSection
        title="Sentyment wobec kandydatów (lubię / nie lubię)"
        description="Głosy sentymentu są zawsze prywatne — nikt nie zobaczy, kto je oddał, a na stronie kandydata widać jedynie sumy. Notatka przy głosie jest natomiast publikowana bez autora; wyłącznie administrator może połączyć ją z autorem."
      >
        <p className="text-sm text-[var(--color-muted-foreground)]">
          Tych ustawień nie da się zmienić — prywatność sentymentu jest regułą
          całego serwisu, a nie preferencją konta.
        </p>
      </SettingsSection>
    </div>
  );
}
