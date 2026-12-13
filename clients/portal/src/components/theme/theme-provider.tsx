import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";

export type ThemeMode = "light" | "dark" | "system";
type ResolvedTheme = "light" | "dark";

type ThemeContextValue = {
  mode: ThemeMode;
  resolved: ResolvedTheme;
  setMode: (mode: ThemeMode) => void;
};

const ThemeContext = createContext<ThemeContextValue | null>(null);
const THEME_STORAGE_KEY = "fsh.theme";
// Settings removed with the appearance page — clear leftovers once so stale
// accent/font classes from older visits cannot leak into the fixed theme.
const LEGACY_KEYS = ["fsh.font", "fsh.accent", "fsh.accent.custom", "fsh.density", "fsh.reduce-motion"];

function readStoredMode(): ThemeMode {
  if (typeof window === "undefined") return "system";
  try {
    const stored = window.localStorage.getItem(THEME_STORAGE_KEY);
    return stored === "light" || stored === "dark" || stored === "system" ? stored : "system";
  } catch {
    return "system";
  }
}

function systemPrefersDark(): boolean {
  return typeof window !== "undefined" && window.matchMedia("(prefers-color-scheme: dark)").matches;
}

function resolve(mode: ThemeMode): ResolvedTheme {
  return mode === "dark" || (mode === "system" && systemPrefersDark()) ? "dark" : "light";
}

function applyDarkClass(next: ResolvedTheme) {
  document.documentElement.classList.toggle("dark", next === "dark");
}

export function ThemeProvider({ children }: { children: ReactNode }) {
  const [mode, setModeState] = useState<ThemeMode>(readStoredMode);
  const [resolved, setResolvedState] = useState<ResolvedTheme>(() => resolve(readStoredMode()));

  useEffect(() => {
    const root = document.documentElement;
    for (const key of LEGACY_KEYS) {
      try { window.localStorage.removeItem(key); } catch { /* storage unavailable */ }
    }
    root.classList.remove("density-compact", "reduce-motion", "theme-ready", "theme-switching", "vt-active");
    for (const cls of [...root.classList]) {
      if (cls.startsWith("accent-")) root.classList.remove(cls);
    }
    root.style.removeProperty("--font-sans");
    for (const stop of [50, 100, 200, 300, 400, 500, 600, 700, 800, 900, 950]) {
      root.style.removeProperty(`--brand-${stop}`);
    }
  }, []);

  useEffect(() => {
    if (mode !== "system") return undefined;
    const mq = window.matchMedia("(prefers-color-scheme: dark)");
    const update = () => {
      const next: ResolvedTheme = mq.matches ? "dark" : "light";
      setResolvedState(next);
      applyDarkClass(next);
    };
    mq.addEventListener("change", update);
    return () => mq.removeEventListener("change", update);
  }, [mode]);

  const setMode = useCallback((next: ThemeMode) => {
    const nextResolved = resolve(next);
    setModeState(next);
    setResolvedState(nextResolved);
    applyDarkClass(nextResolved);
    try {
      window.localStorage.setItem(THEME_STORAGE_KEY, next);
    } catch {
      /* storage unavailable */
    }
  }, []);

  const value = useMemo<ThemeContextValue>(
    () => ({ mode, resolved, setMode }),
    [mode, resolved, setMode],
  );

  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
}

export function useTheme() {
  const ctx = useContext(ThemeContext);
  if (!ctx) throw new Error("useTheme must be used within ThemeProvider");
  return ctx;
}
