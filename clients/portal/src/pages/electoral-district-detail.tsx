import { Link, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useQuery } from "@tanstack/react-query";
import { ArrowLeft, ArrowRight, MapPin, Users } from "lucide-react";
import { getElectoralDistrict } from "@/api/civic";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent } from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { UnitChat } from "@/components/civic/unit-chat";

export function ElectoralDistrictDetailPage() {
  const { t } = useTranslation("civic");
  const { electoralDistrictId = "" } = useParams();

  const district = useQuery({
    queryKey: ["civic", "electoral-district", electoralDistrictId],
    queryFn: () => getElectoralDistrict(electoralDistrictId),
    enabled: Boolean(electoralDistrictId),
  });

  if (district.isLoading) {
    return (
      <div className="mx-auto w-full max-w-3xl space-y-4 px-4 py-12 md:px-6">
        <Skeleton className="h-8 w-40" />
        <Skeleton className="h-40 rounded-xl" />
        <Skeleton className="h-64 rounded-xl" />
      </div>
    );
  }

  if (district.isError || !district.data) {
    return (
      <div className="mx-auto w-full max-w-3xl px-4 py-16 md:px-6">
        <p className="text-sm text-[var(--color-muted-foreground)]">{t("district.notFound")}</p>
        <Button asChild variant="outline" size="sm" className="mt-4">
          <Link to="/electoral-districts">{t("district.back")}</Link>
        </Button>
      </div>
    );
  }

  const d = district.data;

  return (
    <div className="mx-auto w-full max-w-3xl space-y-6 px-4 py-12 md:px-6">
      <Link
        to="/electoral-districts"
        className="inline-flex items-center gap-1.5 text-xs font-medium text-[var(--color-muted-foreground)] hover:text-[var(--color-foreground)]"
      >
        <ArrowLeft className="size-3.5" aria-hidden />
        {t("district.back")}
      </Link>

      <Card>
        <CardContent className="p-6">
          <span className="font-mono text-[11px] uppercase tracking-wider text-[var(--color-muted-foreground)]">
            {d.code}
          </span>
          <h1 className="mt-1 font-display text-2xl font-semibold tracking-tight">{d.name}</h1>
          <div className="mt-3 flex flex-wrap items-center gap-2">
            <Badge variant="outline">
              <MapPin className="mr-1 size-3" aria-hidden />
              {d.seatCity ?? t("districts.noSeat")}
            </Badge>
            <Badge variant="outline">
              <Users className="mr-1 size-3" aria-hidden />
              {t("districts.candidates", { count: d.representativeCount })}
            </Badge>
          </div>
          <Button asChild size="sm" className="mt-5">
            <Link to={`/representatives?electoralDistrictId=${d.id}`}>
              {t("districts.view")}
              <ArrowRight className="size-4" aria-hidden />
            </Link>
          </Button>
        </CardContent>
      </Card>

      <UnitChat kind="electoral" id={d.id} title={d.name} />
    </div>
  );
}
