import { useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft, ArrowRight, Loader2, MapPin, Search, UserRound } from "lucide-react";
import { toast } from "sonner";
import {
  createCandidate,
  getMyCandidate,
  getMyCivicProfile,
  listElectoralDistricts,
  searchCandidates,
  type CandidateInput,
} from "@/api/civic";
import { useAuth } from "@/auth/use-auth";
import { ApiRequestError } from "@/lib/api-client";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { BrowsingScopeBar, type BrowsingScope } from "@/components/civic/browsing-scope";
import { ImageInput } from "@/components/file/image-input";
import { t } from "@/locales/pl";

const PAGE_SIZE = 12;

export function CandidatesPage() {
  const { isAuthenticated, user } = useAuth();
  const queryClient = useQueryClient();
  const [params, setParams] = useSearchParams();
  const [createPhotoUrl, setCreatePhotoUrl] = useState("");

  const myCandidate = useQuery({
    queryKey: ["civic", "my-candidate"],
    queryFn: getMyCandidate,
    enabled: isAuthenticated,
  });
  const myProfile = useQuery({
    queryKey: ["civic", "profile", "me"],
    queryFn: getMyCivicProfile,
    enabled: isAuthenticated,
  });
  const create = useMutation({
    mutationFn: (input: CandidateInput) => createCandidate(input),
    onSuccess: () => {
      toast.success(t("civic.candidates.created"));
      void queryClient.invalidateQueries({ queryKey: ["civic", "candidates"] });
      void queryClient.invalidateQueries({ queryKey: ["civic", "my-candidate"] });
      void queryClient.invalidateQueries({ queryKey: ["civic", "points"] });
    },
    onError: (e) =>
      toast.error(
        e instanceof ApiRequestError
          ? (e.problem?.detail ?? e.problem?.title ?? e.message)
          : t("civic.candidates.createError"),
      ),
  });

  const term = params.get("search") ?? "";
  const tag = params.get("tag") ?? "";
  const scopeParam = params.get("scope") ?? "all";
  const manualDistrictId = params.get("electoralDistrictId") ?? "";
  const myElectoralDistrictId = myProfile.data?.electoralDistrictId ?? null;
  // "Moje terytorium" resolves to the viewer's own Sejm district; "Wszystko"
  // (and the default for anonymous visitors) leaves the manual district pick.
  const electoralDistrictId =
    scopeParam === "mine" && myElectoralDistrictId ? myElectoralDistrictId : manualDistrictId;
  const page = Math.max(1, Number(params.get("page") ?? "1") || 1);

  const districts = useQuery({
    queryKey: ["civic", "electoral-districts"],
    queryFn: () => listElectoralDistricts(),
    staleTime: 5 * 60_000,
  });

  const results = useQuery({
    queryKey: ["civic", "candidates", { term, electoralDistrictId, tag, page }],
    queryFn: () =>
      searchCandidates({
        search: term || undefined,
        electoralDistrictId: electoralDistrictId || undefined,
        tag: tag || undefined,
        pageNumber: page,
        pageSize: PAGE_SIZE,
      }),
    placeholderData: (prev) => prev,
  });

  const update = (next: Record<string, string | null>) => {
    const merged = new URLSearchParams(params);
    for (const [key, value] of Object.entries(next)) {
      if (value) merged.set(key, value);
      else merged.delete(key);
    }
    setParams(merged, { replace: true });
  };

  const onSubmit = (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const value = String(form.get("search") ?? "").trim();
    const tagValue = String(form.get("tag") ?? "").trim();
    update({ search: value || null, tag: tagValue || null, page: null });
  };

  // The breadcrumb's Sejm segment ("Sejm nr …") is the only electoral scope;
  // the territorial segments map to "Wszystko" for this candidate list.
  const browsingScope: BrowsingScope = electoralDistrictId
    ? { mode: "electoral", electoralDistrictId }
    : { mode: "all" };
  const onBrowsingScopeChange = (next: BrowsingScope) => {
    if (next.mode === "electoral") {
      update({ electoralDistrictId: next.electoralDistrictId, scope: null, page: null });
    } else if (next.mode === "mine") {
      update({ scope: "mine", electoralDistrictId: null, page: null });
    } else {
      update({ scope: "all", electoralDistrictId: null, page: null });
    }
  };

  const totalPages = results.data?.totalPages ?? 0;

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-12 md:px-6">
      <header className="max-w-2xl">
        <h1 className="font-display text-3xl font-semibold tracking-tight">{t("civic.candidates.title")}</h1>
        <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">{t("civic.candidates.subtitle")}</p>
      </header>

      <div className="mt-6 flex flex-wrap items-center gap-3">
        <BrowsingScopeBar scope={browsingScope} onScopeChange={onBrowsingScopeChange} />
        {isAuthenticated ? (
          <select
            value={scopeParam === "mine" ? "mine" : "all"}
            onChange={(e) =>
              update({ scope: e.target.value, electoralDistrictId: null, page: null })
            }
            aria-label={t("civic.candidates.scopeAria")}
            className="h-10 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm"
          >
            <option value="mine" disabled={!myElectoralDistrictId}>
              {t("civic.candidates.scopeMine")}
            </option>
            <option value="all">{t("civic.candidates.scopeAll")}</option>
          </select>
        ) : null}
      </div>

      {isAuthenticated && !myCandidate.isLoading && !myCandidate.data ? (
        <Card className="mt-6">
          <CardContent className="p-5">
            <h2 className="font-display text-lg font-semibold">{t("civic.candidates.createTitle")}</h2>
            <p className="mt-1 text-sm text-[var(--color-muted-foreground)]">
              {t("civic.candidates.createBody")}
            </p>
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
                create.mutate({
                  fullName: text("fullName") ?? "",
                  party: text("party"),
                  bio: text("bio"),
                  bodyMarkdown: text("bodyMarkdown"),
                  tags: parsedTags && parsedTags.length > 0 ? parsedTags : null,
                  photoUrl: createPhotoUrl.trim() || null,
                  email: text("email"),
                  castVoteOnMe: form.get("castVoteOnMe") !== null,
                });
              }}
            >
              <Input
                name="fullName"
                required
                defaultValue={myProfile.data?.displayName ?? ""}
                placeholder={t("civic.candidates.fullName")}
                aria-label={t("civic.candidates.fullName")}
                className="h-10"
              />
              <Input
                name="party"
                placeholder={t("civic.candidates.party")}
                aria-label={t("civic.candidates.party")}
                className="h-10"
              />
              <Input
                name="email"
                type="email"
                placeholder={t("civic.candidates.email")}
                aria-label={t("civic.candidates.email")}
                className="h-10"
              />
              <div className="sm:col-span-2">
                <p className="mb-2 text-sm font-medium">{t("civic.candidates.photoLabel")}</p>
                <ImageInput
                  value={createPhotoUrl}
                  onChange={setCreatePhotoUrl}
                  ownerType="User"
                  ownerId={user?.id ?? null}
                  shape="square"
                />
              </div>
              <textarea
                name="bio"
                placeholder={t("civic.candidates.bio")}
                aria-label={t("civic.candidates.bio")}
                className="h-24 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm sm:col-span-2"
              />
              <textarea
                name="bodyMarkdown"
                placeholder={t("civic.candidates.programPlaceholder")}
                aria-label={t("civic.candidates.programPlaceholder")}
                className="h-32 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm sm:col-span-2"
              />
              <Input
                name="tags"
                placeholder={t("civic.candidates.tagsPlaceholder")}
                aria-label={t("civic.candidates.tagsPlaceholder")}
                className="h-10 sm:col-span-2"
              />
              <label className="flex items-center gap-2 text-sm sm:col-span-2">
                <input type="checkbox" name="castVoteOnMe" defaultChecked className="size-4" />
                {t("civic.candidates.castVoteOnMe")}
              </label>
              <div className="sm:col-span-2">
                <Button type="submit" disabled={create.isPending} className="h-10">
                  {create.isPending ? <Loader2 className="size-4 animate-spin" aria-hidden /> : null}
                  {t("civic.candidates.createCta")}
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>
      ) : null}

      <div className="mt-6 flex flex-col gap-3 sm:flex-row sm:items-center">
        <form onSubmit={onSubmit} className="flex flex-1 gap-2">
          <Input
            key={term}
            name="search"
            defaultValue={term}
            placeholder={t("civic.candidates.searchPlaceholder")}
            aria-label={t("civic.candidates.searchPlaceholder")}
            className="h-10"
          />
          <Input
            key={tag}
            name="tag"
            defaultValue={tag}
            placeholder="Tag"
            aria-label="Filtruj po tagu"
            className="h-10 max-w-40"
          />
          <Button type="submit" variant="secondary" className="h-10">
            <Search className="size-4" aria-hidden />
            {t("civic.candidates.searchCta")}
          </Button>
        </form>

        <select
          value={electoralDistrictId}
          onChange={(e) =>
            update({ electoralDistrictId: e.target.value || null, scope: "all", page: null })
          }
          aria-label={t("civic.candidates.districtFilter")}
          className="h-10 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm"
        >
          <option value="">{t("civic.candidates.allDistricts")}</option>
          {districts.data?.map((d) => (
            <option key={d.id} value={d.id}>
              {d.code} — {d.name}
            </option>
          ))}
        </select>
      </div>

      <p className="mt-4 text-xs text-[var(--color-muted-foreground)]">
        {t("civic.candidates.resultCount", { count: results.data?.totalCount ?? 0 })}
      </p>

      <div className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
        {results.isLoading
          ? Array.from({ length: 6 }).map((_, i) => <Skeleton key={i} className="h-44 rounded-xl" />)
          : results.data?.items.length
            ? results.data.items.map((r) => (
                <Card key={r.id} className="h-full">
                  <CardContent className="flex h-full flex-col p-5">
                    <div className="flex items-center gap-3">
                      <span className="grid size-11 place-items-center overflow-hidden rounded-full bg-[var(--color-primary-soft)] text-[var(--color-primary)]">
                        {r.photoUrl ? (
                          <img src={r.photoUrl} alt="" className="size-full object-cover" />
                        ) : (
                          <UserRound className="size-5" aria-hidden />
                        )}
                      </span>
                      <div className="min-w-0">
                        <p className="truncate font-medium">{r.fullName}</p>
                        <p className="truncate text-xs text-[var(--color-muted-foreground)]">
                          {r.party ?? t("civic.candidates.independent")}
                        </p>
                      </div>
                    </div>

                    <p className="mt-3 flex items-center gap-1.5 text-xs text-[var(--color-muted-foreground)]">
                      <MapPin className="size-3.5" aria-hidden />
                      {r.electoralDistrictName}
                    </p>

                    {r.tags && r.tags.length > 0 ? (
                      <div className="mt-2 flex flex-wrap gap-1.5">
                        {r.tags.map((tagName) => (
                          <button
                            key={tagName}
                            type="button"
                            onClick={() => update({ tag: tagName, page: null })}
                            className="cursor-pointer"
                          >
                            <Badge variant="outline">{tagName}</Badge>
                          </button>
                        ))}
                      </div>
                    ) : null}

                    {r.bio ? (
                      <p className="mt-2 line-clamp-3 text-sm text-[var(--color-muted-foreground)]">{r.bio}</p>
                    ) : null}

                    <Button asChild size="sm" variant="outline" className="mt-auto self-start pt-0">
                      <Link to={`/kandydaci/${r.id}`}>{t("civic.candidates.viewProfile")}</Link>
                    </Button>
                  </CardContent>
                </Card>
              ))
            : (
              <p className="text-sm text-[var(--color-muted-foreground)]">{t("civic.candidates.empty")}</p>
            )}
      </div>

      {totalPages > 1 ? (
        <div className="mt-8 flex items-center justify-center gap-3">
          <Button
            variant="outline"
            size="sm"
            disabled={page <= 1}
            onClick={() => update({ page: String(page - 1) })}
          >
            <ArrowLeft className="size-4" aria-hidden />
            {t("civic.candidates.previous")}
          </Button>
          <span className="text-xs text-[var(--color-muted-foreground)]">
            {t("civic.candidates.pageOf", { page, total: totalPages })}
          </span>
          <Button
            variant="outline"
            size="sm"
            disabled={page >= totalPages}
            onClick={() => update({ page: String(page + 1) })}
          >
            {t("civic.candidates.next")}
            <ArrowRight className="size-4" aria-hidden />
          </Button>
        </div>
      ) : null}
    </div>
  );
}
