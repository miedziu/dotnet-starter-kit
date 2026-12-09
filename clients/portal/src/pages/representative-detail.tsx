import { Link, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useQuery } from "@tanstack/react-query";
import { ArrowLeft, Mail, MapPin, UserRound } from "lucide-react";
import { getRepresentative } from "@/api/civic";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { RepresentativeSupportCard } from "@/components/civic/support-card";

export function RepresentativeDetailPage() {
  const { t } = useTranslation("civic");
  const { representativeId = "" } = useParams();

  const profile = useQuery({
    queryKey: ["civic", "representative", representativeId],
    queryFn: () => getRepresentative(representativeId),
    enabled: Boolean(representativeId),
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
          <Link to="/representatives">{t("profile.back")}</Link>
        </Button>
      </div>
    );
  }

  const r = profile.data;

  return (
    <div className="mx-auto w-full max-w-3xl px-4 py-12 md:px-6">
      <Link
        to="/representatives"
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
        <RepresentativeSupportCard representativeId={r.id} />
      </div>
    </div>
  );
}
