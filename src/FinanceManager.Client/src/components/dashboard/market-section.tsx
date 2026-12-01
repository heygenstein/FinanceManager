import { RefreshCw } from "lucide-react"
import { motion } from "motion/react"
import { QuoteColumn } from "@/components/market/quote-card"
import { Button } from "@/components/ui/button"
import { Skeleton } from "@/components/ui/skeleton"
import { FEATURED_SYMBOLS } from "@/lib/market"
import { useMarket } from "@/lib/queries"
import { cn } from "@/lib/utils"
import { SectionHeader } from "./section-header"

// Piyasa sayfası: öne çıkan dört gösterge, aralarında dikey ayraçlarla sütunlar halinde.
export function MarketSection() {
  const { data: quotes, isLoading, isError, refetch, isFetching } = useMarket()
  const featured = FEATURED_SYMBOLS.map((s) => quotes?.find((q) => q.symbol === s)).filter((q) => q !== undefined)

  return (
    <section>
      <SectionHeader
        kicker="Piyasalar"
        title="Gün içi seyir"
        description="Noktalı çizgi önceki kapanışı gösterir; çizginin üstü kazanç, altı kayıp."
        action={
          <Button variant="ghost" size="sm" onClick={() => refetch()} disabled={isFetching} className="text-muted-foreground">
            <RefreshCw className={cn("size-3.5", isFetching && "animate-spin")} />
            Yenile
          </Button>
        }
      />

      {isError && (
        <p className="deck mb-4 border-l-2 border-negative pl-3 text-sm">
          Piyasa verileri şu an alınamadı. İnternet bağlantısını kontrol edip “Yenile”ye basın.
        </p>
      )}

      <div className="grid gap-y-8 sm:grid-cols-2 lg:grid-cols-4 lg:divide-x lg:divide-rule">
        {isLoading
          ? Array.from({ length: 4 }).map((_, i) => <Skeleton key={i} className="mx-4 h-56" />)
          : featured.map((q, i) => (
              <motion.div
                key={q.symbol}
                className="px-0 sm:px-5 lg:first:pl-0 lg:last:pr-0"
                initial={{ opacity: 0 }}
                animate={{ opacity: 1 }}
                transition={{ delay: i * 0.08, duration: 0.5 }}
              >
                <QuoteColumn quote={q} />
              </motion.div>
            ))}
      </div>
    </section>
  )
}
