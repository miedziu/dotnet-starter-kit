import { Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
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
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";

const PAGE_SIZE = 12;

export function CandidatesPage() {
  const { t } = useTranslation("civic");
  const { isAuthenticated } = useAuth();
  const queryClient = useQueryClient();
  const [params, setParams] = useSearchParams();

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
      toast.success(t("candidates.created"));
      void queryClient.invalidateQueries({ queryKey: ["civic", "candidates"] });
      void queryClient.invalidateQueries({ queryKey: ["civic", "my-candidate"] });
      void queryClient.invalidateQueries({ queryKey: ["civic", "points"] });
    },
    onError: (e) =>
      toast.error(
        e instanceof ApiRequestError
          ? (e.problem?.detail ?? e.problem?.title ?? e.message)
          : t("candidates.createError"),
      ),
  });

  const term = params.get("search") ?? "";
  const electoralDistrictId = params.get("electoralDistrictId") ?? "";
  const page = Math.max(1, Number(params.get("page") ?? "1") || 1);

  const districts = useQuery({
    queryKey: ["civic", "electoral-districts"],
    queryFn: () => listElectoralDistricts(),
    staleTime: 5 * 60_000,
  });

  const results = useQuery({
    queryKey: ["civic", "candidates", { term, electoralDistrictId, page }],
    queryFn: () =>
      searchCandidates({
        search: term || undefined,
        electoralDistrictId: electoralDistrictId || undefined,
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
    const value = String(new FormData(event.currentTarget).get("search") ?? "").trim();
    update({ search: value || null, page: null });
  };

  const totalPages = results.data?.totalPages ?? 0;

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-12 md:px-6">
      <header className="max-w-2xl">
        <h1 className="font-display text-3xl font-semibold tracking-tight">{t("candidates.title")}</h1>
        <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">{t("candidates.subtitle")}</p>
      </header>

      {isAuthenticated && !myCandidate.isLoading && !myCandidate.data ? (
        <Card className="mt-6">
          <CardContent className="p-5">
            <h2 className="font-display text-lg font-semibold">{t("candidates.createTitle")}</h2>
            <p className="mt-1 text-sm text-[var(--color-muted-foreground)]">
              {t("candidates.createBody")}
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
                create.mutate({
                  fullName: text("fullName") ?? "",
                  party: text("party"),
                  bio: text("bio"),
                  photoUrl: text("photoUrl"),
                  email: text("email"),
                  castVoteOnMe: form.get("castVoteOnMe") !== null,
                });
              }}
            >
              <Input
                name="fullName"
                required
                defaultValue={myProfile.data?.displayName ?? ""}
                placeholder={t("candidates.fullName")}
                aria-label={t("candidates.fullName")}
                className="h-10"
              />
              <Input
                name="party"
                placeholder={t("candidates.party")}
                aria-label={t("candidates.party")}
                className="h-10"
              />
              <Input
                name="email"
                type="email"
                placeholder={t("candidates.email")}
                aria-label={t("candidates.email")}
                className="h-10"
              />
              <Input
                name="photoUrl"
                placeholder={t("candidates.photoUrl")}
                aria-label={t("candidates.photoUrl")}
                className="h-10"
              />
              <textarea
                name="bio"
                placeholder={t("candidates.bio")}
                aria-label={t("candidates.bio")}
                className="h-24 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 py-2 text-sm sm:col-span-2"
              />
              <label className="flex items-center gap-2 text-sm sm:col-span-2">
                <input type="checkbox" name="castVoteOnMe" defaultChecked className="size-4" />
                {t("candidates.castVoteOnMe")}
              </label>
              <div className="sm:col-span-2">
                <Button type="submit" disabled={create.isPending} className="h-10">
                  {create.isPending ? <Loader2 className="size-4 animate-spin" aria-hidden /> : null}
                  {t("candidates.createCta")}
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
            placeholder={t("candidates.searchPlaceholder")}
            aria-label={t("candidates.searchPlaceholder")}
            className="h-10"
          />
          <Button type="submit" variant="secondary" className="h-10">
            <Search className="size-4" aria-hidden />
            {t("candidates.searchCta")}
          </Button>
        </form>

        <select
          value={electoralDistrictId}
          onChange={(e) => update({ electoralDistrictId: e.target.value || null, page: null })}
          aria-label={t("candidates.districtFilter")}
          className="h-10 rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm"
        >
          <option value="">{t("candidates.allDistricts")}</option>
          {districts.data?.map((d) => (
            <option key={d.id} value={d.id}>
              {d.code} — {d.name}
            </option>
          ))}
        </select>
      </div>

      <p className="mt-4 text-xs text-[var(--color-muted-foreground)]">
        {t("candidates.resultCount", { count: results.data?.totalCount ?? 0 })}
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
                          {r.party ?? t("candidates.independent")}
                        </p>
                      </div>
                    </div>

                    <p className="mt-3 flex items-center gap-1.5 text-xs text-[var(--color-muted-foreground)]">
                      <MapPin className="size-3.5" aria-hidden />
                      {r.electoralDistrictName}
                    </p>

                    {r.bio ? (
                      <p className="mt-2 line-clamp-3 text-sm text-[var(--color-muted-foreground)]">{r.bio}</p>
                    ) : null}

                    <Button asChild size="sm" variant="outline" className="mt-auto self-start pt-0">
                      <Link to={`/candidates/${r.id}`}>{t("candidates.viewProfile")}</Link>
                    </Button>
                  </CardContent>
                </Card>
              ))
            : (
              <p className="text-sm text-[var(--color-muted-foreground)]">{t("candidates.empty")}</p>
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
            {t("candidates.previous")}
          </Button>
          <span className="text-xs text-[var(--color-muted-foreground)]">
            {t("candidates.pageOf", { page, total: totalPages })}
          </span>
          <Button
            variant="outline"
            size="sm"
            disabled={page >= totalPages}
            onClick={() => update({ page: String(page + 1) })}
          >
            {t("candidates.next")}
            <ArrowRight className="size-4" aria-hidden />
          </Button>
        </div>
      ) : null}
    </div>
  );
}
