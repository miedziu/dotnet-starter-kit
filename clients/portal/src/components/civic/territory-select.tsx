import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { listCities, listCommunes, listCountries } from "@/api/civic";
import { VOIVODESHIPS, districtsOf } from "@/data/terc";
import { t } from "@/locales/pl";

const SELECT_CLASS =
  "h-10 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm disabled:opacity-60";

export type TerritoryTriple = {
  voivodeshipCode: number;
  districtCode: number;
  /** 0 = not selected (commune is optional). */
  communeCode: number;
  /** 0 = not selected; auto-filled for single-city communes. */
  cityCode: number;
};

const EMPTY_TERRITORY: TerritoryTriple = {
  voivodeshipCode: 0,
  districtCode: 0,
  communeCode: 0,
  cityCode: 0,
};

function useCities(communeCode: number) {
  return useQuery({
    queryKey: ["civic", "cities", communeCode],
    queryFn: () => listCities(communeCode),
    enabled: communeCode > 0,
    staleTime: 30 * 60_000,
  });
}

/** Voivodeship → powiat → commune → city selects (communes and cities from the API). */
export function TerritoryTripleSelect({
  value,
  onChange,
  disabled = false,
}: {
  value: TerritoryTriple;
  onChange: (next: TerritoryTriple) => void;
  disabled?: boolean;
}) {
  const powiaty = value.voivodeshipCode ? districtsOf(value.voivodeshipCode) : [];
  const communes = useQuery({
    queryKey: ["civic", "communes", value.districtCode],
    queryFn: () => listCommunes(value.districtCode),
    enabled: value.districtCode > 0,
    staleTime: 30 * 60_000,
  });
  const cities = useCities(value.communeCode);
  const singleCity = cities.data?.length === 1;
  const singleCityCode = singleCity ? cities.data![0].code : 0;

  // A commune with exactly one city-level locality is represented by that
  // locality: fill it in automatically and lock the city select.
  useEffect(() => {
    if (!singleCity || value.cityCode === singleCityCode) return;
    onChange({ ...value, cityCode: singleCityCode });
    // onChange identity follows the parent's setState; re-emit only when the auto-fill changes.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [singleCity, singleCityCode, value.cityCode]);

  return (
    <div
      className={
        value.communeCode > 0
          ? "grid gap-3 sm:grid-cols-2 lg:grid-cols-4"
          : "grid gap-3 sm:grid-cols-3"
      }
    >
      <select
        aria-label={t("civic.scope.voivodeship")}
        value={value.voivodeshipCode || ""}
        disabled={disabled}
        onChange={(e) =>
          onChange({
            voivodeshipCode: Number(e.target.value),
            districtCode: 0,
            communeCode: 0,
            cityCode: 0,
          })
        }
        className={SELECT_CLASS}
      >
        <option value="">{t("civic.scope.chooseVoivodeship")}</option>
        {VOIVODESHIPS.map((v) => (
          <option key={v.code} value={v.code}>
            {v.name}
          </option>
        ))}
      </select>

      <select
        aria-label={t("civic.scope.district")}
        value={value.districtCode || ""}
        disabled={disabled || !value.voivodeshipCode}
        onChange={(e) =>
          onChange({
            voivodeshipCode: value.voivodeshipCode,
            districtCode: Number(e.target.value),
            communeCode: 0,
            cityCode: 0,
          })
        }
        className={SELECT_CLASS}
      >
        <option value="">{t("civic.scope.chooseDistrict")}</option>
        {powiaty.map((d) => (
          <option key={d.code} value={d.code}>
            {d.name}
          </option>
        ))}
      </select>

      <select
        aria-label={t("civic.scope.commune")}
        value={value.communeCode || ""}
        disabled={disabled || !value.districtCode || communes.isLoading}
        onChange={(e) =>
          onChange({
            voivodeshipCode: value.voivodeshipCode,
            districtCode: value.districtCode,
            communeCode: Number(e.target.value),
            cityCode: 0,
          })
        }
        className={SELECT_CLASS}
      >
        <option value="">{t("civic.scope.chooseCommune")}</option>
        {communes.data?.map((c) => (
          <option key={c.code} value={c.code}>
            {c.name}
          </option>
        ))}
      </select>

      {value.communeCode > 0 ? (
        <select
          aria-label={t("civic.scope.city")}
          value={singleCity ? singleCityCode : value.cityCode || ""}
          disabled={disabled || cities.isLoading || singleCity}
          onChange={(e) => onChange({ ...value, cityCode: Number(e.target.value) })}
          className={SELECT_CLASS}
        >
          {!singleCity ? <option value="">{t("civic.scope.chooseCity")}</option> : null}
          {cities.data?.map((c) => (
            <option key={c.code} value={c.code}>
              {c.name}
            </option>
          ))}
        </select>
      ) : null}
    </div>
  );
}

export type ProposalScopeValue = { level: string; scopeId: number };

/** Proposal scope picker: Country | Voivodeship | District | Commune | City territory node. */
export function ProposalScopeSelect({
  value,
  onChange,
  disabled = false,
}: {
  value: ProposalScopeValue;
  onChange: (next: ProposalScopeValue) => void;
  disabled?: boolean;
}) {
  const [triple, setTriple] = useState<TerritoryTriple>(EMPTY_TERRITORY);

  const countries = useQuery({
    queryKey: ["civic", "countries"],
    queryFn: listCountries,
    staleTime: 5 * 60_000,
  });
  const cities = useCities(value.level === "Country" ? 0 : triple.communeCode);
  const singleCity = cities.data?.length === 1;

  useEffect(() => {
    let scopeId: number | null = null;
    if (value.level === "Country") {
      scopeId = countries.data?.[0]?.id ?? 1;
    } else if (value.level === "Voivodeship" && triple.voivodeshipCode > 0) {
      scopeId = triple.voivodeshipCode;
    } else if (value.level === "District" && triple.districtCode > 0) {
      scopeId = triple.districtCode;
    } else if (value.level === "Commune" && triple.communeCode > 0) {
      scopeId = triple.communeCode;
    } else if (value.level === "City" && triple.cityCode > 0 && !singleCity) {
      scopeId = triple.cityCode;
    }

    const nextScopeId = scopeId ?? 0;
    if (nextScopeId !== value.scopeId) {
      onChange({ level: value.level, scopeId: nextScopeId });
    }
    // onChange identity follows the parent's setState; re-emit only on selection changes.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [value.level, value.scopeId, triple, countries.data, singleCity]);

  return (
    <div className="space-y-3">
      <select
        aria-label={t("civic.scope.level")}
        value={value.level}
        disabled={disabled}
        onChange={(e) => onChange({ level: e.target.value, scopeId: 0 })}
        className={SELECT_CLASS}
      >
        <option value="Country">{t("civic.scope.country")}</option>
        <option value="Voivodeship">{t("civic.scope.voivodeship")}</option>
        <option value="District">{t("civic.scope.district")}</option>
        <option value="Commune">{t("civic.scope.commune")}</option>
        <option value="City" disabled={singleCity}>
          {t("civic.scope.city")}
        </option>
      </select>

      {value.level === "Country" ? (
        <p className="text-sm text-[var(--color-muted-foreground)]">
          {countries.data?.[0]?.name ?? "Polska"}
        </p>
      ) : (
        <>
          <TerritoryTripleSelect value={triple} onChange={setTriple} disabled={disabled} />
          {value.level === "City" && singleCity ? (
            <p className="text-xs text-[var(--color-muted-foreground)]">
              {t("civic.scope.citySingleHint")}
            </p>
          ) : null}
        </>
      )}
    </div>
  );
}
