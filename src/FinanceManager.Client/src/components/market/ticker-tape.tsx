import { formatPercent, formatPrice } from "@/lib/format"
import type { MarketQuote } from "@/lib/types"
import { cn } from "@/lib/utils"

// "Piyasa hattı": ajans bandı gibi sürekli akan fiyat şeridi. Üzerine gelince durur.
// Kesintisiz döngü için liste iki kez yan yana çizilir ve şerit %50 kaydırılır.
export function TickerTape({ quotes }: { quotes: MarketQuote[] }) {
  if (quotes.length === 0) return <div className="rule-b h-9" />
  const items = [...quotes, ...quotes]

  return (
    <div className="rule-b flex items-stretch">
      <div className="kicker flex shrink-0 items-center border-r border-rule bg-ink pr-3 pl-2 text-background">Piyasa hattı</div>
      <div className="group fade-x relative flex-1 overflow-hidden">
        <div
          className="flex w-max animate-marquee py-2 group-hover:[animation-play-state:paused]"
          style={{ "--marquee-duration": `${quotes.length * 7}s` } as React.CSSProperties}
        >
          {items.map((q, i) => {
            const up = q.changePercent >= 0
            return (
              <div key={`${q.symbol}-${i}`} className="flex shrink-0 items-baseline gap-2 px-4 text-[13px]" aria-hidden={i >= quotes.length}>
                <span className="font-medium">{q.name}</span>
                <span className="font-mono tabular">{formatPrice(q.price, q.assetClass === "Index" ? "" : q.currency)}</span>
                <span className={cn("font-mono text-xs tabular", up ? "text-positive" : "text-negative")}>
                  {up ? "▲" : "▼"} {formatPercent(Math.abs(q.changePercent), false)}
                </span>
                <span className="pl-4 text-muted-foreground/50">·</span>
              </div>
            )
          })}
        </div>
      </div>
    </div>
  )
}
