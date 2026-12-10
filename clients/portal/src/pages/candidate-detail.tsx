import { Link, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Loader2, Mail, MapPin, UserRound } from "lucide-react";
import { toast } from "sonner";
import {
  deleteMyCandidate,
  getCandidate,
  reactivateMyCandidate,
  updateMyCandidate,
  withdrawMyCandidate,
  type CandidateInput,
} from "@/api/civic";
import { ApiRequestError } from "@/lib/api-client";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { CandidateSupportCard } from "@/components/civic/support-card";

function errorText(error: unknown, fallback: string): string {
  if (error instanceof ApiRequestError) {
    return error.problem?.detail ?? error.problem?.title ?? error.message;
  }
  return fallback;
}

export function CandidateDetailPage() {
  const { t } = useTranslation("civic");
  const { candidateId = "" } = useParams();
  const queryClient = useQueryClient();

  const invalidateCandidate = () => {
    void queryClient.invalidateQueries({ queryKey: ["civic", "candidate", candidateId] });
    void queryClient.invalidateQueries({ queryKey: ["civic", "candidates"] });
    void queryClient.invalidateQueries({ queryKey: ["civic", "my-candidate"] });
    void queryClient.invalidateQueries({ queryKey: ["civic", "support"] });
    void queryClient.invalidateQueries({ queryKey: ["civic", "points"] });
  };

  const update = useMutation({
    mutationFn: (input: CandidateInput) => updateMyCandidate(input),
    onSuccess: () => {
      toast.success(t("candidates.saved"));
      invalidateCandidate();
    },
    onError: (e) => toast.error(errorText(e, t("candidates.lifecycleError"))),
  });
  const withdraw = useMutation({
    mutationFn: () => withdrawMyCandidate(),
    onSuccess: () => {
      toast.success(t("candidates.saved"));
      invalidateCandidate();
    },
    onError: (e) => toast.error(errorText(e, t("candidates.lifecycleError"))),
  });
  const reactivate = useMutation({
    mutationFn: () => reactivateMyCandidate(),
    onSuccess: () => {
      toast.success(t("candidates.saved"));
      invalidateCandidate();
    },
    onError: (e) => toast.error(errorText(e, t("candidates.lifecycleError"))),
  });
  const remove = useMutation({
    mutationFn: () => deleteMyCandidate(),
    onSuccess: () => {
      toast.success(t("candidates.saved"));
      invalidateCandidate();
    },
    onError: (e) => toast.error(errorText(e, t("candidates.lifecycleError"))),
  });
  const lifecycleBusy = update.isPending || withdraw.isPending || reactivate.isPending || remove.isPending;

  const profile = useQuery({
    queryKey: ["civic", "candidate", candidateId],
    queryFn: () => getCandidate(candidateId),
    enabled: Boolean(candidateId),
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
        <p className="text-sm text-[var(--color-muted-foreground)]">{t("profile.notFound")}</p>
        <Button asChild variant="outline" size="sm" className="mt-4">
          <Link to="/candidates">{t("profile.back")}</Link>
        </Button>
      </div>
    );
  }

  const r = profile.data;

  return (
    <div className="mx-auto w-full max-w-3xl px-4 py-12 md:px-6">
      <Link
        to="/candidates"
        className="inline-flex items-center gap-1.5 text-xs font-medium text-[var(--color-muted-foreground)] hover:text-[var(--color-foreground)]"
      >
        <ArrowLeft className="size-3.5" aria-hidden />
        {t("profile.back")}
      </Link>

      <Card className="mt-4">
        <CardContent className="p-6">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center">
            <span className="grid size-16 shrink-0 place-items-center overflow-hidden rounded-full bg-[var(--color-primary-soft)] text-[var(--color-primary)]">
              {r.photoUrl ? (
                <img src={r.photoUrl} alt="" className="size-full object-cover" />
              ) : (
                <UserRound className="size-7" aria-hidden />
              )}
            </span>
            <div className="min-w-0">
              <h1 className="font-display text-2xl font-semibold tracking-tight">{r.fullName}</h1>
              <p className="mt-0.5 text-sm text-[var(--color-muted-foreground)]">
                {r.party ?? t("candidates.independent")}
              </p>
              <div className="mt-2 flex flex-wrap items-center gap-2">
                <Badge variant="outline">
                  <MapPin className="mr-1 size-3" aria-hidden />
                  {r.electoralDistrictName}
                </Badge>
                {!r.isActive ? <Badge variant="danger">{t("profile.inactive")}</Badge> : null}
              </div>
            </div>
          </div>

          {r.bio ? (
            <section className="mt-6">
              <h2 className="text-[11.5px] font-semibold uppercase tracking-wider text-[var(--color-muted-foreground)]">
                {t("profile.about")}
              </h2>
              <p className="mt-2 whitespace-pre-line text-sm leading-relaxed">{r.bio}</p>
            </section>
          ) : null}

          <div className="mt-6 grid gap-3 sm:grid-cols-2">
            {r.email ? (
              <div className="rounded-lg border border-[var(--color-border)] p-3">
                <p className="text-[11px] uppercase tracking-wider text-[var(--color-muted-foreground)]">
                  {t("profile.email")}
                </p>
                <a
                  href={`mailto:${r.email}`}
                  className="mt-1 inline-flex items-center gap-1.5 text-sm text-[var(--color-primary)] hover:underline"
                >
                  <Mail className="size-3.5" aria-hidden />
                  {r.email}
                </a>
              </div>
            ) : null}
            <div className="rounded-lg border border-[var(--color-border)] p-3">
              <p className="text-[11px] uppercase tracking-wider text-[var(--color-muted-foreground)]">
                {t("profile.registered")}
              </p>
              <p className="mt-1 text-sm">
                {new Intl.DateTimeFormat("pl-PL", { dateStyle: "medium" }).format(new Date(r.createdAtUtc))}
              </p>
            </div>
          </div>
        </CardContent>
      </Card>

      <div className="mt-4">
        <CandidateSupportCard candidateId={r.id} />
      </div>

      {r.isMine && !r.isElectionEnded ? (
        <Card className="mt-4">
          <CardContent className="p-6">
            <h2 className="font-display text-lg font-semibold">{t("candidates.editTitle")}</h2>
            <form
              className="mt-4 grid gap-3 sm:grid-cols-2"
              onSubmit={(event) => {
                event.preventDefault();
                const form = new FormData(event.currentTarget);
                const text = (name: string) => {
                  const value = String(form.get(name) ?? "").trim();
                  return value || null;
                };
                update.mutate({
                  fullName: text("fullName") ?? "",
                  party: text("party"),
                  bio: text("bio"),
                  photoUrl: text("photoUrl"),
                  email: text("email"),
                });
              }}
            >
              <Input name="fullName" required defaultValue={r.fullName} aria-label={t("candidates.fullName")} className="h-10" />
              <Input name="party" defaultValue={r.party ?? ""} placeholder={t("candidates.party")} aria-label={t("candidates.party")} className="h-10" />
              <Input name="email" type="email" defaultValue={r.email ?? ""} placeholder={t("candidates.email")} aria-label={t("candidates.email")} className="h-10" />
              <Input name="photoUrl" defaultValue={r.photoUrl ?? ""} placeholder={t("candidates.photoUrl")} aria-label={t("candidates.photoUrl")} className="h-10" />
              <textarea
                name="bio"
                defaultValue={r.bio ?? ""}
                placeholder={t("candidates.bio")}
                aria-label={t("candidates.bio")}
                className="h-24 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm sm:col-span-2"
              />
              <div className="flex flex-wrap gap-2 sm:col-span-2">
                <Button type="submit" disabled={lifecycleBusy}>
                  {update.isPending ? <Loader2 className="size-4 animate-spin" aria-hidden /> : null}
                  {t("candidates.saveCta")}
                </Button>
                {r.isActive ? (
                  <Button type="button" variant="outline" disabled={lifecycleBusy} onClick={() => withdraw.mutate()}>
                    {t("candidates.withdrawCta")}
                  </Button>
                ) : (
                  <Button type="button" variant="outline" disabled={lifecycleBusy} onClick={() => reactivate.mutate()}>
                    {t("candidates.reactivateCta")}
                  </Button>
                )}
                <Button
                  type="button"
                  variant="destructive"
                  disabled={lifecycleBusy}
                  onClick={() => {
                    if (window.confirm(t("candidates.deleteCta") + "?")) remove.mutate();
                  }}
                >
                  {t("candidates.deleteCta")}
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>
      ) : null}
    </div>
  );
}
