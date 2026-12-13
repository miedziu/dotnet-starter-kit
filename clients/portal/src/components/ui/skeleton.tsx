import * as React from "react";
import { cn } from "@/lib/cn";

/**
 * Skeleton — high-contrast placeholder block. Use instead of
 * "Loading…" copy for any content that has predictable dimensions
 * (rows, cards, charts). While loading, a slow wash drifts between two
 * muted fills (globals.css `.skeleton`); only the background color
 * animates, never opacity or position.
 */
export const Skeleton = React.forwardRef<HTMLDivElement, React.HTMLAttributes<HTMLDivElement>>(
  ({ className, ...props }, ref) => (
    <div ref={ref} className={cn("skeleton h-4 w-full", className)} {...props} />
  ),
);
Skeleton.displayName = "Skeleton";
