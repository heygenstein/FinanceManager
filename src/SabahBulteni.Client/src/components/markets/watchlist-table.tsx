import { X } from "lucide-react"
import { AnimatedNumber, Delta } from "@/components/money"
import { Sparkline } from "@/components/sparkline"
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip"
import { formatPrice } from "@/lib/format"
import { priceFormat } from "@/lib/market"
import { useRemoveFromWatchlist } from "@/lib/queries"
import type { WatchlistEntry } from "@/lib/types"
import { cn } from "@/lib/utils"

// Gazetenin borsa tablosu: menkul, son fiyat, değişim, gün içi seyir ve 52 haftalık aralık.
export function WatchlistTable({
  entries,
  selected,
  onSelect,
}: {
  entries: WatchlistEntry[]
  selected: string | null
  onSelect: (symbol: string) => void
}) {
  const remove = useRemoveFromWatchlist()

  return (
    <table className="w-full text-sm">
      <thead>
        <tr className="kicker border-b border-ink text-left text-[10px] text-muted-foreground">
          <th className="py-2 font-semibold">Menkul</th>
          <th className="py-2 text-right font-semibold">Son</th>
          <th className="py-2 text-right font-semibold">Değişim</th>
          <th className="hidden py-2 pl-6 font-semibold md:table-cell">Gün içi</th>
          <th className="hidden py-2 pl-6 font-semibold lg:table-cell">52 hafta</th>
          <th className="w-6" />
        </tr>
      </thead>
      <tbody>
        {entries.map((e) => {
          const q = e.quote
          const up = (q?.changePercent ?? 0) >= 0
          const isSelected = selected === e.symbol
          return (
            <tr
              key={e.instrumentId}
              onClick={() => onSelect(e.symbol)}
              className={cn(
                "group cursor-pointer border-b border-rule transition-colors hover:bg-accent/60",
                isSelected && "bg-accent/80 shadow-[inset_3px_0_0_0_var(--ink)]",
              )}
            >
              <td className="py-2.5 pl-3">
                <div className="font-medium">{e.name}</div>
                <div className="font-mono text-[11px] text-muted-foreground">{e.symbol}</div>
              </td>
              <td className="py-2.5 text-right font-mono tabular">
                {q ? <AnimatedNumber value={q.price} format={priceFormat(q)} /> : <span className="text-muted-foreground">—</span>}
              </td>
              <td className="py-2.5 text-right">
                {q && (
                  <div className="flex flex-col items-end">
                    <Delta value={q.changePercent} />
                    <span className={cn("font-mono text-[11px] tabular", up ? "text-positive" : "text-negative")}>
                      {q.change >= 0 ? "+" : "−"}
                      {formatPrice(Math.abs(q.change), q.assetClass === "Index" ? "" : q.currency, q.price)}
                    </span>
                  </div>
                )}
              </td>
              <td className="hidden h-12 w-36 py-2 pl-6 md:table-cell">
                {q && q.sparkline.length > 1 && <Sparkline values={q.sparkline} baseline={q.previousClose} positive={up} hatch={false} />}
              </td>
              <td className="hidden w-44 py-2.5 pl-6 lg:table-cell">
                <RangeBar low={e.week52Low} high={e.week52High} value={q?.price ?? null} />
              </td>
              <td className="pr-2 text-right">
                <Tooltip>
                  <TooltipTrigger asChild>
                    <button
                      aria-label="Listeden çıkar"
                      onClick={(ev) => {
                        ev.stopPropagation()
                        remove.mutate(e)
                      }}
                      className="text-muted-foreground opacity-0 transition-opacity group-hover:opacity-100 hover:text-negative focus-visible:opacity-100"
                    >
                      <X className="size-3.5" />
                    </button>
                  </TooltipTrigger>
                  <TooltipContent>Listeden çıkar</TooltipContent>
                </Tooltip>
              </td>
            </tr>
          )
        })}
      </tbody>
    </table>
  )
}

// 52 haftalık aralık cetveli: en düşük ─────●───── en yüksek. Nokta bugünkü fiyatın yeri.
function RangeBar({ low, high, value }: { low: number | null; high: number | null; value: number | null }) {
  if (low === null || high === null || value === null || high <= low) return <span className="text-xs text-muted-foreground">—</span>
  const position = Math.min(100, Math.max(0, ((value - low) / (high - low)) * 100))
  const fmt = (v: number) => formatPrice(v, "")

  return (
    <div>
      <div className="relative h-2.5">
        <div className="absolute inset-x-0 top-1/2 border-t border-ink/50" />
        <div className="absolute top-0 left-0 h-full border-l border-ink/50" />
        <div className="absolute top-0 right-0 h-full border-r border-ink/50" />
        <div className="absolute top-1/2 size-2 -translate-x-1/2 -translate-y-1/2 rounded-full bg-ink" style={{ left: `${position}%` }} />
      </div>
      <div className="mt-0.5 flex justify-between font-mono text-[10px] text-muted-foreground tabular">
        <span>{fmt(low)}</span>
        <span>{fmt(high)}</span>
      </div>
    </div>
  )
}
