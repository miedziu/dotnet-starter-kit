import { createContext } from "react";
import type { SseEvent, SseStatus } from "@/sse/sse-context";

export type SseStatusValue = {
  status: SseStatus;
  eventCount: number;
};

export type SseEventsValue = {
  events: SseEvent[];
};

export const SseStatusContext = createContext<SseStatusValue | null>(null);
export const SseEventsContext = createContext<SseEventsValue | null>(null);
