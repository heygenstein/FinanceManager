import { formatDistanceToNowStrict, parseISO } from "date-fns"
import { tr } from "date-fns/locale"
import { RefreshCw } from "lucide-react"
import { Skeleton } from "@/components/ui/skeleton"
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip"
import { useDataSources, useRefreshDataSource } from "@/lib/queries"
import { cn } from "@/lib/utils"

const ago = (iso: string | null) => (iso ? formatDistanceToNowStrict(parseISO(iso), { locale: tr, addSuffix: true }) : "hiç")

// Veri tazeliği: her kaynağın son başarılı çekimi. Bir kaynak sessizce bozulursa burada görünür.
export function DataSourcesPanel() {
  const { data, isLoading } = useDataSources()
  const refresh = useRefreshDataSource()

  if (isLoading || !data) return <Skeleton className="h-32" />

  return (
    <ul className="divide-y divide-rule">
      <li className="flex items-start gap-3 py-2.5">
        <StatusDot ok />
        <div className="flex-1">
          <div className="text-sm font-medium">Canlı fiyatlar</div>
          <div className="text-xs text-muted-foreground">Yahoo Finance · her istekte, 60 sn önbellek · borsa ~15 dk gecikmeli</div>
        </div>
      </li>
      {data.map((s) => (
        <li key={s.source} className="flex items-start gap-3 py-2.5">
          <StatusDot ok={!s.isStale && (s.lastRunSucceeded || s.lastRunAt === null)} warn={s.isStale} />
          <div className="min-w-0 flex-1">
            <div className="text-sm font-medium">{s.title}</div>
            <div className="text-xs text-muted-foreground">
              Son başarılı: {ago(s.lastSuccessAt)}
              {s.lastItemCount > 0 && ` · ${s.lastItemCount} kayıt`}
            </div>
            {s.lastError && (
              <Tooltip>
                <TooltipTrigger asChild>
                  <div className="mt-0.5 truncate text-xs text-negative">Son deneme başarısız: {s.lastError}</div>
                </TooltipTrigger>
                <TooltipContent className="max-w-sm">{s.lastError}</TooltipContent>
              </Tooltip>
            )}
          </div>
          <Tooltip>
            <TooltipTrigger asChild>
              <button
                onClick={() => refresh.mutate(s.source)}
                disabled={refresh.isPending}
                aria-label="Şimdi güncelle"
                className="mt-0.5 text-muted-foreground hover:text-foreground"
              >
                <RefreshCw className={cn("size-3.5", refresh.isPending && refresh.variables === s.source && "animate-spin")} />
              </button>
            </TooltipTrigger>
            <TooltipContent>Şimdi güncelle</TooltipContent>
          </Tooltip>
        </li>
      ))}
      <li className="pt-2.5 text-[11px] text-muted-foreground italic">
        Zamanlanmış işler bilgisayar açıkken çalışır; açılışta kaçırılan veriler tamamlanır. Ayrıntı:{" "}
        <a href="/hangfire" target="_blank" className="underline underline-offset-2 hover:text-foreground">
          iş paneli
        </a>
      </li>
    </ul>
  )
}

function StatusDot({ ok, warn }: { ok?: boolean; warn?: boolean }) {
  return (
    <span
      className={cn(
        "mt-1.5 inline-block size-2 shrink-0 rounded-full",
        ok ? "bg-positive" : warn ? "bg-chart-3" : "bg-negative",
      )}
    />
  )
}
