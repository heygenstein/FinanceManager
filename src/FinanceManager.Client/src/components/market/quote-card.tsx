import { Clock } from "lucide-react"
import { motion } from "motion/react"
import { AnimatedNumber, Delta } from "@/components/money"
import { Sparkline } from "@/components/sparkline"
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip"
import { formatPrice, formatTime } from "@/lib/format"
import { priceFormat } from "@/lib/market"
import type { MarketQuote } from "@/lib/types"
import { cn } from "@/lib/utils"

const assetLabels: Record<MarketQuote["assetClass"], string> = {
  Index: "Endeks",
  Currency: "Döviz",
  Commodity: "Emtia",
  Crypto: "Kripto",
}

// Öne çıkan gösterge kartı: büyük animasyonlu fiyat + gün içi grafik.
export function QuoteCard({ quote }: { quote: MarketQuote }) {
  const up = quote.changePercent >= 0

  return (
    <motion.div
      whileHover={{ y: -2 }}
      transition={{ type: "spring", stiffness: 400, damping: 30 }}
      className="surface group relative flex h-full flex-col overflow-hidden rounded-2xl"
    >
      {/* Yön rengine göre çok hafif bir arka plan ışıması */}
      <div
        className={cn(
          "pointer-events-none absolute -top-16 -right-16 size-40 rounded-full opacity-0 blur-3xl transition-opacity duration-500 group-hover:opacity-100",
          up ? "bg-positive/15" : "bg-negative/15",
        )}
      />

      <div className="relative p-4 pb-0">
        <div className="flex items-start justify-between gap-2">
          <div>
            <div className="text-sm font-medium">{quote.name}</div>
            <div className="text-[11px] tracking-wide text-muted-foreground uppercase">{assetLabels[quote.assetClass]}</div>
          </div>
          <Delta value={quote.changePercent} />
        </div>

        <div className="mt-3 font-mono text-2xl font-semibold tracking-tight">
          <AnimatedNumber value={quote.price} format={priceFormat(quote)} />
        </div>
        <div className={cn("mt-0.5 font-mono text-xs tabular", up ? "text-positive" : "text-negative")}>
          {quote.change >= 0 ? "+" : "−"}
          {formatPrice(Math.abs(quote.change), quote.assetClass === "Index" ? "" : quote.currency)}
          <span className="text-muted-foreground"> bugün</span>
        </div>
      </div>

      <div className="relative mt-2 min-h-16 flex-1 text-muted-foreground">
        <Sparkline values={quote.sparkline} baseline={quote.previousClose} positive={up} />
      </div>

      <SourceLine quote={quote} className="relative border-t border-border/60 px-4 py-2" />
    </motion.div>
  )
}

// Kompakt satır: diğer göstergeler için.
export function QuoteRow({ quote }: { quote: MarketQuote }) {
  const up = quote.changePercent >= 0
  return (
    <div className="grid grid-cols-[1fr_auto] items-center gap-x-3 gap-y-0.5 rounded-lg px-2 py-2 transition-colors hover:bg-muted/50 sm:grid-cols-[1fr_72px_auto]">
      <div className="min-w-0">
        <div className="truncate text-sm font-medium">{quote.name}</div>
        <div className="text-[11px] text-muted-foreground">{assetLabels[quote.assetClass]}</div>
      </div>
      <div className="hidden h-7 text-muted-foreground sm:block">
        <Sparkline values={quote.sparkline} baseline={quote.previousClose} positive={up} strokeWidth={1.25} />
      </div>
      <div className="text-right">
        <div className="font-mono text-sm tabular">
          <AnimatedNumber value={quote.price} format={priceFormat(quote)} />
        </div>
        <Delta value={quote.changePercent} size="xs" />
      </div>
    </div>
  )
}

export function SourceLine({ quote, className }: { quote: MarketQuote; className?: string }) {
  return (
    <Tooltip>
      <TooltipTrigger asChild>
        <div className={cn("flex items-center gap-1.5 text-[11px] text-muted-foreground", className)}>
          <Clock className="size-3" />
          <span className="tabular">{formatTime(quote.asOf)}</span>
          {quote.isDelayed && <span>· gecikmeli</span>}
          <span className="ml-auto truncate opacity-70">{quote.source.split(" (")[0]}</span>
        </div>
      </TooltipTrigger>
      <TooltipContent side="bottom">
        Kaynak: {quote.source}
        {quote.isDelayed ? " · yaklaşık 15 dk gecikmeli" : ""}
      </TooltipContent>
    </Tooltip>
  )
}
