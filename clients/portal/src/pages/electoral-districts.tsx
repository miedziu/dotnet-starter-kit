import { useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useQuery } from "@tanstack/react-query";
import { ArrowRight, MapPin } from "lucide-react";
import { listElectoralDistricts } from "@/api/civic";
import { Card, CardContent } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";

/**
 * Clickable areas of /mapa-okregi.jpg (512x487), copied from the original
 * site's constituency map. Several districts consist of two disjoint parts
 * (11, 16, 18, 38), hence 45 areas for the 41 districts.
 */
type DistrictMapArea = {
  shape: "circle" | "rect";
  coords: string;
  number: number;
  label: string;
};

const DISTRICT_MAP_AREAS: DistrictMapArea[] = [
  { shape: "circle", coords: "80,306,34", number: 1, label: "Okr 1 Legnica" },
  { shape: "circle", coords: "125,360,24", number: 2, label: "Okr 2 Wałbrzych" },
  { shape: "circle", coords: "148,309,30", number: 3, label: "Okr 3 Wrocław" },
  { shape: "rect", coords: "167,113,210,192", number: 4, label: "Okr 4 Bydgoszcz" },
  { shape: "circle", coords: "245,162,33", number: 5, label: "Okr 5 Toruń" },
  { shape: "circle", coords: "417,301,33", number: 6, label: "Okr 6 Lublin" },
  { shape: "rect", coords: "449,222,502,368", number: 7, label: "Okr 7 Chełm" },
  { shape: "rect", coords: "30,178,92,270", number: 8, label: "Okr 8 Zielona Góra" },
  { shape: "circle", coords: "277,263,14", number: 9, label: "Okr 9 Łódź" },
  { shape: "circle", coords: "281,300,26", number: 10, label: "Okr 10 Piotrków Trybunalski" },
  { shape: "circle", coords: "239,273,23", number: 11, label: "Okr 11 Sieradz" },
  { shape: "circle", coords: "263,235,18", number: 11, label: "Okr 11 Sieradz" },
  { shape: "circle", coords: "281,420,18", number: 12, label: "Okr 12 Kraków I" },
  { shape: "circle", coords: "292,387,18", number: 13, label: "Okr 13 Kraków II" },
  { shape: "circle", coords: "327,460,38", number: 14, label: "Okr 14 Nowy Sącz" },
  { shape: "circle", coords: "333,401,24", number: 15, label: "Okr 15 Tarnów" },
  { shape: "rect", coords: "280,152,340,187", number: 16, label: "Okr 16 Płock" },
  { shape: "rect", coords: "267,187,312,223", number: 16, label: "Okr 16 Płock" },
  { shape: "circle", coords: "354,283,32", number: 17, label: "Okr 17 Radom" },
  { shape: "circle", coords: "405,210,32", number: 18, label: "Okr 18 Siedlce" },
  { shape: "rect", coords: "348,142,384,186", number: 18, label: "Okr 18 Siedlce" },
  { shape: "circle", coords: "346,223,12", number: 19, label: "Okr 19 Warszawa I" },
  { shape: "circle", coords: "344,220,31", number: 20, label: "Okr 20 Warszawa II" },
  { shape: "circle", coords: "189,352,32", number: 21, label: "Okr 21 Opole" },
  { shape: "circle", coords: "450,442,54", number: 22, label: "Okr 22 Krosno" },
  { shape: "circle", coords: "390,385,32", number: 23, label: "Okr 23 Rzeszów" },
  { shape: "circle", coords: "435,139,45", number: 24, label: "Okr 24 Białystok" },
  { shape: "rect", coords: "210,50,256,110", number: 25, label: "Okr 25 Gdańsk" },
  { shape: "rect", coords: "144,24,206,100", number: 26, label: "Okr 26 Gdynia" },
  { shape: "circle", coords: "237,437,28", number: 27, label: "Okr 27 Bielsko-Biała" },
  { shape: "circle", coords: "250,336,22", number: 28, label: "Okr 28 Częstochowa" },
  { shape: "circle", coords: "229,372,14", number: 29, label: "Okr 29 Gliwice" },
  { shape: "circle", coords: "215,400,16", number: 30, label: "Okr 30 Rybnik" },
  { shape: "circle", coords: "248,388,11", number: 31, label: "Okr 31 Katowice" },
  { shape: "circle", coords: "266,373,15", number: 32, label: "Okr 32 Sosnowiec" },
  { shape: "circle", coords: "333,345,38", number: 33, label: "Okr 33 Kielce" },
  { shape: "rect", coords: "260,52,308,128", number: 34, label: "Okr 34 Elbląg" },
  { shape: "circle", coords: "361,91,42", number: 35, label: "Okr 35 Olsztyn" },
  { shape: "rect", coords: "125,245,216,280", number: 36, label: "Okr 36 Kalisz" },
  { shape: "rect", coords: "170,198,230,242", number: 37, label: "Okr 37 Konin" },
  { shape: "rect", coords: "98,150,166,188", number: 38, label: "Okr 38 Piła" },
  { shape: "rect", coords: "95,188,122,237", number: 38, label: "Okr 38 Piła" },
  { shape: "circle", coords: "144,211,20", number: 39, label: "Okr 39 Poznań" },
  { shape: "rect", coords: "80,50,138,145", number: 40, label: "Okr 40 Koszalin" },
  { shape: "rect", coords: "20,73,79,166", number: 41, label: "Okr 41 Szczecin" },
];

export function ElectoralDistrictsPage() {
  const { t } = useTranslation("civic");
  const [term, setTerm] = useState("");

  const districts = useQuery({
    queryKey: ["civic", "electoral-districts", term],
    queryFn: () => listElectoralDistricts(term.trim() || undefined),
    staleTime: 5 * 60_000,
  });

  // Unfiltered list for the map: area clicks resolve okr number -> district GUID.
  const mapDistricts = useQuery({
    queryKey: ["civic", "electoral-districts"],
    queryFn: () => listElectoralDistricts(),
    staleTime: 5 * 60_000,
  });

  const districtByNumber = new Map(
    (mapDistricts.data ?? []).map((d) => [d.number, d]),
  );

  return (
    <div className="mx-auto w-full max-w-6xl px-4 py-12 md:px-6">
      <header className="max-w-2xl">
        <h1 className="font-display text-3xl font-semibold tracking-tight">{t("districts.title")}</h1>
        <p className="mt-2 text-sm text-[var(--color-muted-foreground)]">{t("districts.subtitle")}</p>
      </header>

      <section className="mt-8">
        <h2 className="font-display text-xl font-semibold tracking-tight">
          Reprezentanci wg okręgów wyborczych – kliknij na mapę
        </h2>
        <figure className="mt-4">
          {mapDistricts.data ? (
            <>
              <img
                src="/mapa-okregi.jpg"
                alt="Okręgi wyborcze do Sejmu RP"
                useMap="#mapa-okregi"
                className="h-auto w-full max-w-[512px]"
              />
              <map name="mapa-okregi">
                {DISTRICT_MAP_AREAS.map((area) => {
                  const district = districtByNumber.get(area.number);
                  if (!district) {
                    return null;
                  }
                  return (
                    <area
                      key={`${area.number}-${area.coords}`}
                      shape={area.shape}
                      coords={area.coords}
                      href={`/electoral-districts/${district.id}`}
                      alt={area.label}
                      title={area.label}
                    />
                  );
                })}
              </map>
            </>
          ) : (
            <img
              src="/mapa-okregi.jpg"
              alt="Okręgi wyborcze do Sejmu RP"
              className="h-auto w-full max-w-[512px]"
            />
          )}
        </figure>
      </section>

      <div className="mt-8 max-w-md">
        <Input
          value={term}
          onChange={(e) => setTerm(e.target.value)}
          placeholder={t("districts.searchPlaceholder")}
          aria-label={t("districts.searchPlaceholder")}
          className="h-10"
        />
      </div>

      <div className="mt-6 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
        {districts.isLoading
          ? Array.from({ length: 9 }).map((_, i) => <Skeleton key={i} className="h-28 rounded-xl" />)
          : districts.data?.length
            ? districts.data.map((d) => (
                <Link key={d.id} to={`/electoral-districts/${d.id}`} className="group">
                  <Card className="h-full transition-colors group-hover:border-[var(--color-primary)]">
                    <CardContent className="flex h-full flex-col p-4">
                      <div className="flex items-center justify-between">
                        <span className="font-mono text-[11px] uppercase tracking-wider text-[var(--color-muted-foreground)]">
                          {d.code}
                        </span>
                        <span className="text-xs text-[var(--color-muted-foreground)]">
                          {t("districts.candidates", { count: d.candidateCount })}
                        </span>
                      </div>
                      <p className="mt-2 font-medium">{d.name}</p>
                      <p className="mt-1 flex items-center gap-1.5 text-xs text-[var(--color-muted-foreground)]">
                        <MapPin className="size-3.5" aria-hidden />
                        {d.seatCity ?? t("districts.noSeat")}
                      </p>
                      <span className="mt-auto inline-flex items-center gap-1 pt-3 text-xs font-medium text-[var(--color-primary)]">
                        {t("districts.view")}
                        <ArrowRight className="size-3.5" aria-hidden />
                      </span>
                    </CardContent>
                  </Card>
                </Link>
              ))
            : (
              <p className="text-sm text-[var(--color-muted-foreground)]">{t("districts.empty")}</p>
            )}
      </div>
    </div>
  );
}
