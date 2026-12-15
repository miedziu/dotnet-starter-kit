const LEVEL_LABEL: Record<string, string> = {
  Country: "Polska",
  Voivodeship: "Województwo",
  District: "Powiat",
  Commune: "Gmina",
};

/** Human label for a scope level (used by Same-level selectors). */
export function scopeLevelLabel(level: string): string {
  return LEVEL_LABEL[level] ?? level;
}
