import { AnimatedNumber, Delta } from "@/components/money"
import { Sparkline } from "@/components/sparkline"
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip"
import { formatPrice, formatTime } from "@/lib/format"
import { priceFormat } from "@/lib/market"
import type { MarketQuote } from "@/lib/types"
import { cn } from "@/lib/utils"

export const assetLabels: Record<MarketQuote["assetClass"], string> = {
  Index: "Endeks",
  Currency: "Döviz",
  Commodity: "Emtia",
  Crypto: "Kripto",
  Equity: "Hisse",
  Fund: "Fon",
}

// Gazetenin piyasa sayfasındaki grafik sütunu: başlık, büyük fiyat, değişim, gün içi grafik ve dipnot.
export function QuoteColumn({ quote }: { quote: MarketQuote }) {
  const up = quote.changePercent >= 0

  return (
    <div className="flex h-full flex-col">
      <div className="flex items-baseline justify-between gap-2">
        <h3 className="headline text-xl">{quote.name}</h3>
        <span className="kicker text-muted-foreground">{assetLabels[quote.assetClass]}</span>
      </div>

      <div className="mt-2 flex items-baseline justify-between gap-3">
        <span className="font-mono text-[1.65rem] font-medium tracking-tight">
          <AnimatedNumber value={quote.price} format={priceFormat(quote)} />
        </span>
        <Delta value={quote.changePercent} className="text-sm" />
      </div>
      <div className={cn("font-mono text-xs tabular", up ? "text-positive" : "text-negative")}>
        {quote.change >= 0 ? "+" : "−"}
        {formatPrice(Math.abs(quote.change), quote.assetClass === "Index" ? "" : quote.currency, quote.price)}
        <span className="text-muted-foreground"> günlük</span>
      </div>

      <div className="mt-3 h-24 flex-1">
        <Sparkline values={quote.sparkline} baseline={quote.previousClose} positive={up} />
      </div>

      <SourceNote quote={quote} className="mt-2" />
    </div>
  )
}

// "Günün rakamları" listesi: ad ........ fiyat  ▲ %
export function QuoteLine({ quote }: { quote: MarketQuote }) {
  return (
    <div className="flex items-baseline py-1.5 text-sm">
      <span className="font-medium">{quote.name}</span>
      <span className="dot-leader" />
      <span className="font-mono tabular">
        <AnimatedNumber value={quote.price} format={priceFormat(quote)} />
      </span>
      <Delta value={quote.changePercent} className="w-20 justify-end" />
    </div>
  )
}

export function SourceNote({ quote, className }: { quote: MarketQuote; className?: string }) {
  return (
    <Tooltip>
      <TooltipTrigger asChild>
        <div className={cn("flex items-center gap-1.5 text-[11px] text-muted-foreground italic", className)}>
          <span className="inline-block w-4 border-t border-dotted border-ink/60" />
          önceki kapanış · {formatTime(quote.asOf)}
          {quote.isDelayed && " · gecikmeli"}
        </div>
      </TooltipTrigger>
      <TooltipContent side="bottom">
        Kaynak: {quote.source}
        {quote.isDelayed ? " · yaklaşık 15 dk gecikmeli" : ""}
      </TooltipContent>
    </Tooltip>
  )
}
