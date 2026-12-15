import { useState } from "react";
import { Link, useParams } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, Loader2, Mail, MapPin, ThumbsDown, ThumbsUp, UserRound } from "lucide-react";
import { toast } from "sonner";
import {
  castCandidateSentiment,
  deleteAdminCandidateSentiment,
  deleteAdminCandidateSentimentNote,
  deleteMyCandidate,
  getCandidate,
  getCandidateSentiment,
  listAdminCandidateSentiment,
  listCandidateSentimentNotes,
  reactivateMyCandidate,
  updateAdminCandidateSentimentNote,
  updateMyCandidate,
  withdrawCandidateSentiment,
  withdrawMyCandidate,
  type CandidateDto,
  type CandidateInput,
} from "@/api/civic";
import { useAuth } from "@/auth/use-auth";
import { ApiRequestError } from "@/lib/api-client";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import {
  Dialog,
  DialogBody,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Skeleton } from "@/components/ui/skeleton";
import { CandidateSupportCard } from "@/components/civic/support-card";
import { MarkdownBody } from "@/components/civic/markdown-body";
import { ImageInput } from "@/components/file/image-input";
import { t } from "@/locales/pl";

const MANAGE_REPUTATION_PERMISSION = "Permissions.Civic.Users.ManageReputation";

function sentimentLabel(sentiment: string): string {
  if (sentiment === "Like") return t("civic.sentiment.like");
  if (sentiment === "Dislike") return t("civic.sentiment.dislike");
  return sentiment;
}

type PendingDelete =
  | { kind: "note"; id: string }
  | { kind: "vote"; id: string };

function errorText(error: unknown, fallback: string): string {
  if (error instanceof ApiRequestError) {
    return error.problem?.detail ?? error.problem?.title ?? error.message;
  }
  return fallback;
}

export function CandidateDetailPage() {
  const { candidateId = "" } = useParams();
  const { isAuthenticated, user } = useAuth();
  const queryClient = useQueryClient();
  const [chosenSentiment, setChosenSentiment] = useState<string | null>(null);
  const [sentimentNote, setSentimentNote] = useState("");
  const [editingSentimentId, setEditingSentimentId] = useState<string | null>(null);
  const [editingNoteText, setEditingNoteText] = useState("");
  const [pendingDelete, setPendingDelete] = useState<PendingDelete | null>(null);

  const isReputationAdmin = (user?.permissions ?? []).includes(MANAGE_REPUTATION_PERMISSION);

  const invalidateCandidate = () => {
    void queryClient.invalidateQueries({ queryKey: ["civic", "candidate", candidateId] });
    void queryClient.invalidateQueries({ queryKey: ["civic", "candidates"] });
    void queryClient.invalidateQueries({ queryKey: ["civic", "my-candidate"] });
    void queryClient.invalidateQueries({ queryKey: ["civic", "support"] });
    void queryClient.invalidateQueries({ queryKey: ["civic", "points"] });
  };

  const invalidateSentiment = () => {
    void queryClient.invalidateQueries({ queryKey: ["civic", "candidate", candidateId, "sentiment"] });
    void queryClient.invalidateQueries({
      queryKey: ["civic", "candidate", candidateId, "sentiment", "notes"],
    });
    void queryClient.invalidateQueries({
      queryKey: ["civic", "candidate", candidateId, "sentiment", "admin"],
    });
  };

  const castSentiment = useMutation({
    mutationFn: (arg: { candidateId: string; sentiment: string; note: string | null }) =>
      castCandidateSentiment(arg.candidateId, arg.sentiment, arg.note),
    onSuccess: () => {
      toast.success(t("civic.sentiment.savedToast"));
      invalidateSentiment();
    },
    onError: (e) => toast.error(errorText(e, t("civic.sentiment.saveError"))),
  });
  const withdrawSentiment = useMutation({
    mutationFn: (id: string) => withdrawCandidateSentiment(id),
    onSuccess: () => {
      toast.success(t("civic.sentiment.withdrawnToast"));
      invalidateSentiment();
    },
    onError: (e) => toast.error(errorText(e, t("civic.sentiment.withdrawError"))),
  });
  const updateAdminNote = useMutation({
    mutationFn: (arg: { sentimentId: string; note: string | null }) =>
      updateAdminCandidateSentimentNote(arg.sentimentId, arg.note),
    onSuccess: () => {
      toast.success(t("civic.sentiment.noteSavedToast"));
      setEditingSentimentId(null);
      setEditingNoteText("");
      invalidateSentiment();
    },
    onError: (e) => toast.error(errorText(e, t("civic.sentiment.noteSaveError"))),
  });
  const deleteAdminNote = useMutation({
    mutationFn: (sentimentId: string) => deleteAdminCandidateSentimentNote(sentimentId),
    onSuccess: () => {
      toast.success(t("civic.sentiment.noteDeletedToast"));
      invalidateSentiment();
    },
    onError: (e) => toast.error(errorText(e, t("civic.sentiment.noteDeleteError"))),
  });
  const deleteAdminVote = useMutation({
    mutationFn: (sentimentId: string) => deleteAdminCandidateSentiment(sentimentId),
    onSuccess: () => {
      toast.success(t("civic.sentiment.voteDeletedToast"));
      invalidateSentiment();
    },
    onError: (e) => toast.error(errorText(e, t("civic.sentiment.voteDeleteError"))),
  });

  const update = useMutation({
    mutationFn: (input: CandidateInput) => updateMyCandidate(input),
    onSuccess: () => {
      toast.success(t("civic.candidates.saved"));
      invalidateCandidate();
    },
    onError: (e) => toast.error(errorText(e, t("civic.candidates.lifecycleError"))),
  });
  const withdraw = useMutation({
    mutationFn: () => withdrawMyCandidate(),
    onSuccess: () => {
      toast.success(t("civic.candidates.saved"));
      invalidateCandidate();
    },
    onError: (e) => toast.error(errorText(e, t("civic.candidates.lifecycleError"))),
  });
  const reactivate = useMutation({
    mutationFn: () => reactivateMyCandidate(),
    onSuccess: () => {
      toast.success(t("civic.candidates.saved"));
      invalidateCandidate();
    },
    onError: (e) => toast.error(errorText(e, t("civic.candidates.lifecycleError"))),
  });
  const remove = useMutation({
    mutationFn: () => deleteMyCandidate(),
    onSuccess: () => {
      toast.success(t("civic.candidates.saved"));
      invalidateCandidate();
    },
    onError: (e) => toast.error(errorText(e, t("civic.candidates.lifecycleError"))),
  });
  const lifecycleBusy = update.isPending || withdraw.isPending || reactivate.isPending || remove.isPending;

  const profile = useQuery({
    queryKey: ["civic", "candidate", candidateId],
    queryFn: () => getCandidate(candidateId),
    enabled: Boolean(candidateId),
  });

  const sentiment = useQuery({
    queryKey: ["civic", "candidate", candidateId, "sentiment"],
    queryFn: () => getCandidateSentiment(candidateId),
    enabled: Boolean(candidateId),
  });
  const sentimentNotes = useQuery({
    queryKey: ["civic", "candidate", candidateId, "sentiment", "notes"],
    queryFn: () => listCandidateSentimentNotes(candidateId),
    enabled: Boolean(candidateId),
  });
  const adminSentiments = useQuery({
    queryKey: ["civic", "candidate", candidateId, "sentiment", "admin"],
    queryFn: () => listAdminCandidateSentiment(candidateId),
    enabled: Boolean(candidateId) && isReputationAdmin,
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
        <p className="text-sm text-[var(--color-muted-foreground)]">{t("civic.profile.notFound")}</p>
        <Button asChild variant="outline" size="sm" className="mt-4">
          <Link to="/kandydaci">{t("civic.profile.back")}</Link>
        </Button>
      </div>
    );
  }

  const r = profile.data;

  const mySentiment = sentiment.data?.mySentiment ?? "None";
  const hasMySentiment = mySentiment === "Like" || mySentiment === "Dislike";
  const canCastSentiment = isAuthenticated && r.isActive && !r.isElectionEnded;
  const sentimentBusy = castSentiment.isPending || withdrawSentiment.isPending;

  const submitSentiment = () => {
    const sentimentToCast =
      chosenSentiment ??
      (hasMySentiment ? mySentiment : null);
    if (!sentimentToCast) return;
    castSentiment.mutate({
      candidateId: r.id,
      sentiment: sentimentToCast,
      note: sentimentNote.trim() || null,
    });
  };

  const confirmPendingDelete = () => {
    if (!pendingDelete) return;
    if (pendingDelete.kind === "note") {
      deleteAdminNote.mutate(pendingDelete.id);
    } else {
      deleteAdminVote.mutate(pendingDelete.id);
    }
    setPendingDelete(null);
  };

  return (
    <div className="mx-auto w-full max-w-3xl px-4 py-12 md:px-6">
      <Link
        to="/kandydaci"
        className="inline-flex items-center gap-1.5 text-xs font-medium text-[var(--color-muted-foreground)] hover:text-[var(--color-foreground)]"
      >
        <ArrowLeft className="size-3.5" aria-hidden />
        {t("civic.profile.back")}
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
                {r.party ?? t("civic.candidates.independent")}
              </p>
              <div className="mt-2 flex flex-wrap items-center gap-2">
                <Badge variant="outline">
                  <MapPin className="mr-1 size-3" aria-hidden />
                  {r.electoralDistrictName}
                </Badge>
                {!r.isActive ? <Badge variant="danger">{t("civic.profile.inactive")}</Badge> : null}
                {r.tags?.map((tagName) => (
                  <Badge key={tagName} variant="brand">
                    {tagName}
                  </Badge>
                ))}
              </div>
            </div>
          </div>

          {r.bio ? (
            <section className="mt-6">
              <h2 className="text-xs font-semibold uppercase tracking-wider text-[var(--color-muted-foreground)]">
                {t("civic.profile.about")}
              </h2>
              <p className="mt-2 whitespace-pre-line text-sm leading-relaxed">{r.bio}</p>
            </section>
          ) : null}

          {r.bodyMarkdown ? (
            <section className="mt-6">
              <h2 className="text-xs font-semibold uppercase tracking-wider text-[var(--color-muted-foreground)]">
                {t("civic.candidates.programLabel")}
              </h2>
              <div className="mt-2">
                <MarkdownBody markdown={r.bodyMarkdown} />
              </div>
            </section>
          ) : null}

          <div className="mt-6 grid gap-3 sm:grid-cols-2">
            {r.email ? (
              <div className="rounded-lg border border-[var(--color-border)] p-3">
                <p className="text-xs uppercase tracking-wider text-[var(--color-muted-foreground)]">
                  {t("civic.profile.email")}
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
              <p className="text-xs uppercase tracking-wider text-[var(--color-muted-foreground)]">
                {t("civic.profile.registered")}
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

      <Card className="mt-4">
        <CardContent className="p-6">
          <h2 className="font-display text-lg font-semibold">{t("civic.sentiment.title")}</h2>
          <p className="mt-2 flex flex-wrap items-center gap-3 text-sm">
            <span className="inline-flex items-center gap-1.5">
              <ThumbsUp className="size-4" aria-hidden />
              {t("civic.sentiment.likesCount", { count: sentiment.data?.likeCount ?? 0 })}
            </span>
            <span aria-hidden>·</span>
            <span className="inline-flex items-center gap-1.5">
              <ThumbsDown className="size-4" aria-hidden />
              {t("civic.sentiment.dislikesCount", { count: sentiment.data?.dislikeCount ?? 0 })}
            </span>
          </p>

          {isAuthenticated && hasMySentiment ? (
            <p className="mt-3 text-sm text-[var(--color-muted-foreground)]">
              {t("civic.sentiment.yours")} {sentimentLabel(mySentiment)}
              {sentiment.data?.myNote ? ` — ${sentiment.data.myNote}` : null}
            </p>
          ) : null}

          {canCastSentiment ? (
            <div className="mt-4">
              <div className="flex flex-wrap gap-2">
                <Button
                  type="button"
                  variant={chosenSentiment === "Like" ? "default" : "outline"}
                  size="sm"
                  aria-pressed={chosenSentiment === "Like"}
                  onClick={() => setChosenSentiment("Like")}
                >
                  <ThumbsUp className="size-4" aria-hidden />
                  {t("civic.sentiment.like")}
                </Button>
                <Button
                  type="button"
                  variant={chosenSentiment === "Dislike" ? "default" : "outline"}
                  size="sm"
                  aria-pressed={chosenSentiment === "Dislike"}
                  onClick={() => setChosenSentiment("Dislike")}
                >
                  <ThumbsDown className="size-4" aria-hidden />
                  {t("civic.sentiment.dislike")}
                </Button>
              </div>
              <textarea
                value={sentimentNote}
                onChange={(e) => setSentimentNote(e.target.value)}
                maxLength={2000}
                placeholder={t("civic.sentiment.notePlaceholder")}
                aria-label={t("civic.sentiment.noteAria")}
                className="mt-3 h-24 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm"
              />
              <p className="mt-1 text-right text-xs tabular-nums text-[var(--color-muted-foreground)]">
                {sentimentNote.length}/2000
              </p>
              <div className="mt-2 flex flex-wrap gap-2">
                <Button
                  type="button"
                  size="sm"
                  disabled={sentimentBusy || (!chosenSentiment && !hasMySentiment)}
                  onClick={submitSentiment}
                >
                  {castSentiment.isPending ? (
                    <Loader2 className="size-4 animate-spin" aria-hidden />
                  ) : null}
                  {t("civic.sentiment.save")}
                </Button>
                {hasMySentiment ? (
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    disabled={sentimentBusy}
                    onClick={() => withdrawSentiment.mutate(r.id)}
                  >
                    {t("civic.sentiment.withdraw")}
                  </Button>
                ) : null}
              </div>
            </div>
          ) : isAuthenticated ? null : (
            <p className="mt-3 text-xs text-[var(--color-muted-foreground)]">
              {t("civic.sentiment.signInHint")}
            </p>
          )}

          {sentimentNotes.data && sentimentNotes.data.length > 0 ? (
            <div className="mt-6">
              <h3 className="text-sm font-semibold">{t("civic.sentiment.opinionsTitle")}</h3>
              <ul className="mt-2 space-y-2">
                {sentimentNotes.data.map((note, index) => (
                  <li
                    key={index}
                    className="flex items-start gap-2 rounded-lg border border-[var(--color-border)] p-3 text-sm"
                  >
                    {note.sentiment === "Like" ? (
                      <ThumbsUp className="mt-0.5 size-4 shrink-0" aria-hidden />
                    ) : (
                      <ThumbsDown className="mt-0.5 size-4 shrink-0" aria-hidden />
                    )}
                    <span className="whitespace-pre-line">{note.note}</span>
                  </li>
                ))}
              </ul>
            </div>
          ) : null}
        </CardContent>
      </Card>

      {isReputationAdmin ? (
        <Card className="mt-4">
          <CardContent className="p-6">
            <h2 className="font-display text-lg font-semibold">
              {t("civic.sentiment.adminTitle")}
            </h2>
            {adminSentiments.isLoading ? (
              <p className="mt-3 text-sm text-[var(--color-muted-foreground)]">{t("common.list.loading")}</p>
            ) : adminSentiments.data && adminSentiments.data.length > 0 ? (
              <ul className="mt-3 space-y-3">
                {adminSentiments.data.map((row) => (
                  <li
                    key={row.id}
                    className="rounded-lg border border-[var(--color-border)] p-3"
                  >
                    <p className="text-sm font-medium">
                      {row.displayName ?? row.userName ?? "—"}
                      <span className="ml-2 text-[var(--color-muted-foreground)]">
                        {sentimentLabel(row.sentiment)}
                      </span>
                    </p>
                    <p className="mt-0.5 text-xs text-[var(--color-muted-foreground)]">
                      {new Intl.DateTimeFormat("pl-PL", {
                        dateStyle: "medium",
                        timeStyle: "short",
                      }).format(new Date(row.createdAtUtc))}
                    </p>
                    {editingSentimentId === row.id ? (
                      <div className="mt-2">
                        <Input
                          value={editingNoteText}
                          onChange={(e) => setEditingNoteText(e.target.value)}
                          maxLength={2000}
                          aria-label={t("civic.sentiment.noteContentAria")}
                          className="h-10"
                        />
                        <div className="mt-2 flex flex-wrap gap-2">
                          <Button
                            type="button"
                            size="sm"
                            disabled={updateAdminNote.isPending}
                            onClick={() =>
                              updateAdminNote.mutate({
                                sentimentId: row.id,
                                note: editingNoteText.trim() || null,
                              })
                            }
                          >
                            {t("civic.sentiment.saveNote")}
                          </Button>
                          <Button
                            type="button"
                            variant="outline"
                            size="sm"
                            onClick={() => {
                              setEditingSentimentId(null);
                              setEditingNoteText("");
                            }}
                          >
                            {t("common.signOut.cancel")}
                          </Button>
                        </div>
                      </div>
                    ) : (
                      <>
                        <p className="mt-2 whitespace-pre-line text-sm">
                          {row.note ?? "—"}
                        </p>
                        <div className="mt-2 flex flex-wrap gap-2">
                          <Button
                            type="button"
                            variant="outline"
                            size="sm"
                            onClick={() => {
                              setEditingSentimentId(row.id);
                              setEditingNoteText(row.note ?? "");
                            }}
                          >
                            {t("civic.sentiment.editNote")}
                          </Button>
                          <Button
                            type="button"
                            variant="outline"
                            size="sm"
                            disabled={deleteAdminNote.isPending}
                            onClick={() => setPendingDelete({ kind: "note", id: row.id })}
                          >
                            {t("civic.sentiment.deleteNote")}
                          </Button>
                          <Button
                            type="button"
                            variant="destructive"
                            size="sm"
                            disabled={deleteAdminVote.isPending}
                            onClick={() => setPendingDelete({ kind: "vote", id: row.id })}
                          >
                            {t("civic.sentiment.deleteVote")}
                          </Button>
                        </div>
                      </>
                    )}
                  </li>
                ))}
              </ul>
            ) : (
              <p className="mt-3 text-sm text-[var(--color-muted-foreground)]">{t("civic.sentiment.noEntries")}</p>
            )}
          </CardContent>
        </Card>
      ) : null}

      {r.isMine && !r.isElectionEnded ? (
        <CandidateEditForm
          candidate={r}
          userId={user?.id ?? null}
          busy={lifecycleBusy}
          saving={update.isPending}
          onSave={(input) => update.mutate(input)}
          onWithdraw={() => withdraw.mutate()}
          onReactivate={() => reactivate.mutate()}
          onRemove={() => remove.mutate()}
        />
      ) : null}

      <Dialog
        open={pendingDelete !== null}
        onOpenChange={(open) => {
          if (!open) setPendingDelete(null);
        }}
      >
        <DialogContent>
          <DialogHeader>
            <DialogTitle>
              {pendingDelete?.kind === "vote" ? t("civic.sentiment.deleteVoteConfirm") : t("civic.sentiment.deleteNoteConfirm")}
            </DialogTitle>
            <DialogDescription>
              {t("civic.sentiment.deleteWarning")}
            </DialogDescription>
          </DialogHeader>
          <DialogBody>
            <p className="text-sm text-[var(--color-muted-foreground)]">
              {t("civic.sentiment.deleteConfirmQuestion")}
            </p>
          </DialogBody>
          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => setPendingDelete(null)}
            >
              {t("common.signOut.cancel")}
            </Button>
            <Button
              type="button"
              variant="destructive"
              size="sm"
              disabled={deleteAdminNote.isPending || deleteAdminVote.isPending}
              onClick={confirmPendingDelete}
            >
              {t("civic.sentiment.delete")}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}

function CandidateEditForm({
  candidate: r,
  userId,
  busy,
  saving,
  onSave,
  onWithdraw,
  onReactivate,
  onRemove,
}: {
  candidate: CandidateDto;
  userId: string | null;
  busy: boolean;
  saving: boolean;
  onSave: (input: CandidateInput) => void;
  onWithdraw: () => void;
  onReactivate: () => void;
  onRemove: () => void;
}) {
  const [photoUrl, setPhotoUrl] = useState(r.photoUrl ?? "");

  return (
    <Card className="mt-4">
      <CardContent className="p-6">
        <h2 className="font-display text-lg font-semibold">{t("civic.candidates.editTitle")}</h2>
        <form
          className="mt-4 grid gap-3 sm:grid-cols-2"
          onSubmit={(event) => {
            event.preventDefault();
            const form = new FormData(event.currentTarget);
            const text = (name: string) => {
              const value = String(form.get(name) ?? "").trim();
              return value || null;
            };
            const tagsRaw = text("tags");
            const parsedTags = tagsRaw
              ? tagsRaw.split(",").map((s) => s.trim()).filter(Boolean)
              : null;
            onSave({
              fullName: text("fullName") ?? "",
              party: text("party"),
              bio: text("bio"),
              bodyMarkdown: text("bodyMarkdown"),
              tags: parsedTags && parsedTags.length > 0 ? parsedTags : null,
              photoUrl: photoUrl.trim() || null,
              email: text("email"),
            });
          }}
        >
          <Input name="fullName" required defaultValue={r.fullName} aria-label={t("civic.candidates.fullName")} className="h-10" />
          <Input name="party" defaultValue={r.party ?? ""} placeholder={t("civic.candidates.party")} aria-label={t("civic.candidates.party")} className="h-10" />
          <Input name="email" type="email" defaultValue={r.email ?? ""} placeholder={t("civic.candidates.email")} aria-label={t("civic.candidates.email")} className="h-10" />
          <div className="sm:col-span-2">
            <p className="mb-2 text-sm font-medium">{t("civic.candidates.photoLabel")}</p>
            <ImageInput
              value={photoUrl}
              onChange={setPhotoUrl}
              ownerType="User"
              ownerId={userId}
              shape="square"
            />
          </div>
          <textarea
            name="bio"
            defaultValue={r.bio ?? ""}
            placeholder={t("civic.candidates.bio")}
            aria-label={t("civic.candidates.bio")}
            className="h-24 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm sm:col-span-2"
          />
          <textarea
            name="bodyMarkdown"
            defaultValue={r.bodyMarkdown ?? ""}
            placeholder={t("civic.candidates.programPlaceholder")}
            aria-label={t("civic.candidates.programPlaceholder")}
            className="h-32 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm sm:col-span-2"
          />
          <Input
            name="tags"
            defaultValue={(r.tags ?? []).join(", ")}
            placeholder={t("civic.candidates.tagsPlaceholder")}
            aria-label={t("civic.candidates.tagsPlaceholder")}
            className="h-10 sm:col-span-2"
          />
          <div className="flex flex-wrap gap-2 sm:col-span-2">
            <Button type="submit" disabled={busy}>
              {saving ? <Loader2 className="size-4 animate-spin" aria-hidden /> : null}
              {t("civic.candidates.saveCta")}
            </Button>
            {r.isActive ? (
              <Button type="button" variant="outline" disabled={busy} onClick={onWithdraw}>
                {t("civic.candidates.withdrawCta")}
              </Button>
            ) : (
              <Button type="button" variant="outline" disabled={busy} onClick={onReactivate}>
                {t("civic.candidates.reactivateCta")}
              </Button>
            )}
            <Button
              type="button"
              variant="destructive"
              disabled={busy}
              onClick={() => {
                if (window.confirm(t("civic.candidates.deleteCta") + "?")) onRemove();
              }}
            >
              {t("civic.candidates.deleteCta")}
            </Button>
          </div>
        </form>
      </CardContent>
    </Card>
  );
}
