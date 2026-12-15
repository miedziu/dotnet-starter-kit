import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { listCommunes, listCountries } from "@/api/civic";
import { VOIVODESHIPS, districtsOf } from "@/data/terc";
import { t } from "@/locales/pl";

const SELECT_CLASS =
  "h-10 w-full rounded-md border border-[var(--color-input)] bg-[var(--color-card)] px-3 text-sm disabled:opacity-60";

export type TerritoryTriple = {
  voivodeshipCode: number;
  districtCode: number;
  communeCode: number;
};

/** Voivodeship → powiat → commune selects (communes fetched from the API). */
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

  return (
    <div className="grid gap-3 sm:grid-cols-3">
      <select
        aria-label={t("civic.scope.voivodeship")}
        value={value.voivodeshipCode || ""}
        disabled={disabled}
        onChange={(e) =>
          onChange({
            voivodeshipCode: Number(e.target.value),
            districtCode: 0,
            communeCode: 0,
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
    </div>
  );
}

export type ProposalScopeValue = { level: string; scopeId: number };

/** Proposal scope picker: Country | Voivodeship | District | Commune territory node. */
export function ProposalScopeSelect({
  value,
  onChange,
  disabled = false,
}: {
  value: ProposalScopeValue;
  onChange: (next: ProposalScopeValue) => void;
  disabled?: boolean;
}) {
  const [triple, setTriple] = useState<TerritoryTriple>({
    voivodeshipCode: 0,
    districtCode: 0,
    communeCode: 0,
  });

  const countries = useQuery({
    queryKey: ["civic", "countries"],
    queryFn: listCountries,
    staleTime: 5 * 60_000,
  });

  useEffect(() => {
    if (value.level === "Country") {
      onChange({ level: "Country", scopeId: countries.data?.[0]?.id ?? 1 });
    } else if (value.level === "Voivodeship" && triple.voivodeshipCode > 0) {
      onChange({ level: value.level, scopeId: triple.voivodeshipCode });
    } else if (value.level === "District" && triple.districtCode > 0) {
      onChange({ level: value.level, scopeId: triple.districtCode });
    } else if (value.level === "Commune" && triple.communeCode > 0) {
      onChange({ level: value.level, scopeId: triple.communeCode });
    }
    // onChange identity follows the parent's setState; re-emit only on selection changes.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [value.level, triple, countries.data]);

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
        <option value="City" disabled>
          {t("civic.scope.citySoon")}
        </option>
      </select>

      {value.level === "Country" ? (
        <p className="text-sm text-[var(--color-muted-foreground)]">
          {countries.data?.[0]?.name ?? "Polska"}
        </p>
      ) : (
        <TerritoryTripleSelect value={triple} onChange={setTriple} disabled={disabled} />
      )}
    </div>
  );
}
