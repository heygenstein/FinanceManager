import { useState } from "react"
import { toast } from "sonner"
import { SectionHeader } from "@/components/dashboard/section-header"
import { DataSourcesPanel } from "@/components/markets/data-sources-panel"
import { InstrumentChart } from "@/components/markets/instrument-chart"
import { InstrumentSearch } from "@/components/markets/instrument-search"
import { TcmbTable } from "@/components/markets/tcmb-table"
import { WatchlistTable } from "@/components/markets/watchlist-table"
import { Skeleton } from "@/components/ui/skeleton"
import { useAddToWatchlist, useWatchlist } from "@/lib/queries"

// Boş listede tek tıkla eklenebilecek öneriler.
const suggestions = [
  { symbol: "THYAO.IS", label: "THY" },
  { symbol: "ASELS.IS", label: "Aselsan" },
  { symbol: "GARAN.IS", label: "Garanti BBVA" },
  { symbol: "BIMAS.IS", label: "BİM" },
  { symbol: "TUPRS.IS", label: "Tüpraş" },
  { symbol: "KCHOL.IS", label: "Koç Holding" },
  { symbol: "BTC-USD", label: "Bitcoin" },
  { symbol: "ETH-USD", label: "Ethereum" },
]

export function MarketsPage() {
  const { data: watchlist, isLoading } = useWatchlist()
  const [selected, setSelected] = useState<string | null>(null)
  const add = useAddToWatchlist()

  // Seçim yoksa listenin ilk menkulü gösterilir.
  const current = selected && watchlist?.some((w) => w.symbol === selected) ? selected : (watchlist?.[0]?.symbol ?? null)
  const missing = suggestions.filter((s) => !watchlist?.some((w) => w.symbol === s.symbol))

  return (
    <div className="space-y-12">
      <header>
        <div className="kicker text-brand">Piyasalar</div>
        <h1 className="headline mt-2 text-5xl">Borsa sayfası</h1>
        <p className="deck mt-2 max-w-2xl text-lg text-muted-foreground">
          Takip ettiğin menkuller, fiyat geçmişleri ve Merkez Bankası'nın resmî kurları.
        </p>
      </header>

      <div className="grid gap-12 lg:grid-cols-12 lg:gap-0 lg:divide-x lg:divide-rule">
        <div className="space-y-10 lg:col-span-8 lg:pr-10">
          <section>
            <SectionHeader kicker="Takip listem" title="Menkuller" description="Satıra tıkla, grafiği aşağıda açılsın." />
            <InstrumentSearch onAdded={setSelected} />

            <div className="mt-4">
              {isLoading ? (
                <Skeleton className="h-48" />
              ) : watchlist && watchlist.length > 0 ? (
                <WatchlistTable entries={watchlist} selected={current} onSelect={setSelected} />
              ) : (
                <p className="deck py-8 text-center text-muted-foreground">
                  Listen boş. Yukarıdan arayarak ya da aşağıdaki önerilerden ekleyebilirsin.
                </p>
              )}
            </div>

            {missing.length > 0 && (
              <div className="mt-4 flex flex-wrap items-baseline gap-x-3 gap-y-2 text-sm">
                <span className="kicker text-muted-foreground">Öneriler</span>
                {missing.map((s) => (
                  <button
                    key={s.symbol}
                    disabled={add.isPending}
                    onClick={() =>
                      add.mutate(s.symbol, {
                        onSuccess: () => {
                          toast.success(`${s.label} takip listesine eklendi`)
                          setSelected(s.symbol)
                        },
                        onError: (e) => toast.error(e.message),
                      })
                    }
                    className="border-b border-dotted border-ink/50 text-muted-foreground hover:border-ink hover:text-foreground disabled:opacity-50"
                  >
                    + {s.label}
                  </button>
                ))}
              </div>
            )}
          </section>

          {current && (
            <section className="rule-thick pt-4">
              <InstrumentChart key={current} symbol={current} />
            </section>
          )}
        </div>

        <aside className="space-y-10 lg:col-span-4 lg:pl-8">
          <section>
            <SectionHeader kicker="Resmî kurlar" title="TCMB" />
            <TcmbTable />
          </section>
          <section id="kaynaklar">
            <SectionHeader kicker="Künye" title="Veri kaynakları" />
            <DataSourcesPanel />
          </section>
        </aside>
      </div>
    </div>
  )
}
