import { t, type StringKey } from "@/locales/pl";

const LEVEL_LABEL: Record<string, StringKey> = {
  Country: "common.scopeLevel.country",
  Voivodeship: "common.scopeLevel.voivodeship",
  District: "common.scopeLevel.district",
  Commune: "common.scopeLevel.commune",
  City: "common.scopeLevel.city",
};

/** Human label for a scope level (used by Same-level selectors). */
export function scopeLevelLabel(level: string): string {
  return LEVEL_LABEL[level] ? t(LEVEL_LABEL[level]) : level;
}
