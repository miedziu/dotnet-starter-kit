import { Suspense, type ReactNode } from "react";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/cn";
import { t } from "@/locales/pl";

export function RouteFallback() {
  return (
    <div className={cn("space-y-6 ")} role="status" aria-busy="true">
      <span className="sr-only">{t("common.list.loading")}</span>
      <Skeleton className="h-3 w-24" />
      <Skeleton className="h-8 w-64" />
      <Skeleton className="h-32 w-full rounded-[20px]" />
    </div>
  );
}

export function SuspenseRoute({ children }: { children: ReactNode }) {
  return <Suspense fallback={<RouteFallback />}>{children}</Suspense>;
}
