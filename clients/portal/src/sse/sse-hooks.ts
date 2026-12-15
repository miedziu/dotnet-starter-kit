import { useContext } from "react";
import {
  SseEventsContext,
  SseStatusContext,
  type SseEventsValue,
  type SseStatusValue,
} from "@/sse/sse-context-def";

/** Status + lifetime counter. Stable across event arrivals — use this in
 *  the topbar dot, status pills, badges. */
export function useSseStatus(): SseStatusValue {
  const ctx = useContext(SseStatusContext);
  if (!ctx) throw new Error("useSseStatus must be used within SseProvider");
  return ctx;
}

/** Full event stream. Mutates on every event — only mount in components
 *  that render the event list (overview live feed, activity page). */
export function useSseEvents(): SseEventsValue {
  const ctx = useContext(SseEventsContext);
  if (!ctx) throw new Error("useSseEvents must be used within SseProvider");
  return ctx;
}

/**
 * Backwards-compat composite hook. Returns status + events + counter
 * together — equivalent to the pre-split API. New consumers should
 * prefer `useSseStatus()` or `useSseEvents()` so they only subscribe to
 * the slice they actually need.
 */
export function useSse(): SseStatusValue & SseEventsValue {
  return { ...useSseStatus(), ...useSseEvents() };
}
