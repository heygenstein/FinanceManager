import { TrendingDown, TrendingUp } from "lucide-react"
import { formatPercent, formatPrice } from "@/lib/format"
import type { MarketQuote } from "@/lib/types"
import { cn } from "@/lib/utils"

// Borsa ekranlarındaki gibi sürekli akan fiyat şeridi. Üzerine gelince durur.
// Kesintisiz döngü için liste iki kez yan yana çizilir ve şerit %50 kaydırılır.
export function TickerTape({ quotes }: { quotes: MarketQuote[] }) {
  if (quotes.length === 0) return null
  const items = [...quotes, ...quotes]

  return (
    <div className="group fade-x relative overflow-hidden border-b border-border/60 bg-background/40 backdrop-blur-md">
      <div
        className="flex w-max animate-marquee gap-8 py-2 pr-8 group-hover:[animation-play-state:paused]"
        style={{ "--marquee-duration": `${quotes.length * 6}s` } as React.CSSProperties}
      >
        {items.map((q, i) => {
          const up = q.changePercent >= 0
          const Icon = up ? TrendingUp : TrendingDown
          return (
            <div key={`${q.symbol}-${i}`} className="flex shrink-0 items-center gap-2 text-[13px]" aria-hidden={i >= quotes.length}>
              <span className="font-medium text-muted-foreground">{q.name}</span>
              <span className="font-mono tabular text-foreground">
                {q.assetClass === "Index" ? formatPrice(q.price, "") : formatPrice(q.price, q.currency)}
              </span>
              <span className={cn("flex items-center gap-0.5 font-mono tabular text-xs", up ? "text-positive" : "text-negative")}>
                <Icon className="size-3.5" />
                {formatPercent(q.changePercent)}
              </span>
            </div>
          )
        })}
      </div>
    </div>
  )
}
