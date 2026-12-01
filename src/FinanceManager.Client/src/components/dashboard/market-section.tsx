import { AlertTriangle, RefreshCw } from "lucide-react"
import { motion } from "motion/react"
import { QuoteCard, QuoteRow } from "@/components/market/quote-card"
import { Button } from "@/components/ui/button"
import { Skeleton } from "@/components/ui/skeleton"
import { FEATURED_SYMBOLS } from "@/lib/market"
import { useMarket } from "@/lib/queries"
import { cn } from "@/lib/utils"

export function MarketSection() {
  const { data: quotes, isLoading, isError, refetch, isFetching } = useMarket()

  const featured = FEATURED_SYMBOLS.map((s) => quotes?.find((q) => q.symbol === s)).filter((q) => q !== undefined)
  const others = quotes?.filter((q) => !FEATURED_SYMBOLS.includes(q.symbol)) ?? []

  return (
    <section>
      <SectionHeading
        title="Piyasalar"
        description="Gün içi değişim ve önceki kapanışa göre seyir"
        action={
          <Button variant="ghost" size="sm" onClick={() => refetch()} disabled={isFetching} className="text-muted-foreground">
            <RefreshCw className={cn("size-3.5", isFetching && "animate-spin")} />
            Yenile
          </Button>
        }
      />

      {isError && (
        <div className="surface flex items-center gap-3 rounded-2xl p-4 text-sm">
          <AlertTriangle className="size-4 text-gold" />
          Piyasa verileri şu an alınamadı. İnternet bağlantısını kontrol edip tekrar deneyin.
        </div>
      )}

      <div className="grid gap-4 xl:grid-cols-[1fr_340px]">
        <div className="grid gap-4 sm:grid-cols-2 2xl:grid-cols-4">
          {isLoading
            ? Array.from({ length: 4 }).map((_, i) => <Skeleton key={i} className="h-[196px] rounded-2xl" />)
            : featured.map((q, i) => (
                <motion.div key={q.symbol} className="h-full" initial={{ opacity: 0, y: 12 }} animate={{ opacity: 1, y: 0 }} transition={{ delay: i * 0.06 }}>
                  <QuoteCard quote={q} />
                </motion.div>
              ))}
        </div>

        <div className="surface rounded-2xl p-2">
          <div className="px-2 pt-1 pb-1.5 text-xs font-medium text-muted-foreground">Diğer göstergeler</div>
          {isLoading
            ? Array.from({ length: 5 }).map((_, i) => <Skeleton key={i} className="mx-2 my-2 h-9" />)
            : others.map((q) => <QuoteRow key={q.symbol} quote={q} />)}
        </div>
      </div>
    </section>
  )
}

export function SectionHeading({ title, description, action }: { title: string; description?: string; action?: React.ReactNode }) {
  return (
    <div className="mb-3 flex items-end justify-between gap-4">
      <div>
        <h2 className="text-base font-semibold tracking-tight">{title}</h2>
        {description && <p className="text-sm text-muted-foreground">{description}</p>}
      </div>
      {action}
    </div>
  )
}
