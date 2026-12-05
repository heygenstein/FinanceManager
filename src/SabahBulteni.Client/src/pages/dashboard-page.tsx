import { format } from "date-fns"
import { tr } from "date-fns/locale"
import { ArrowRight, Database, Plus, Trash2 } from "lucide-react"
import { motion } from "motion/react"
import { Link } from "react-router"
import { CashflowChart } from "@/components/dashboard/cashflow-chart"
import { CategoryBreakdown } from "@/components/dashboard/category-breakdown"
import { KpiCards } from "@/components/dashboard/kpi-cards"
import { MarketSection } from "@/components/dashboard/market-section"
import { SectionHeader } from "@/components/dashboard/section-header"
import { SpendingPaceChart } from "@/components/dashboard/spending-pace-chart"
import { useAppActions } from "@/components/layout/app-actions"
import { QuoteLine } from "@/components/market/quote-card"
import { DisclosureList } from "@/components/news/disclosure-list"
import { NewsWire } from "@/components/news/news-wire"
import { TransactionRow } from "@/components/transactions/transaction-row"
import { Button } from "@/components/ui/button"
import { Skeleton } from "@/components/ui/skeleton"
import { formatTime } from "@/lib/format"
import { buildDeck, buildHeadline, buildMarketParagraph } from "@/lib/headline"
import { isBistOpen } from "@/lib/market"
import { useDisclosures, useIpoBoard, useMarket, useNews, useOverview, useSampleData, useTransactions, useWatchlist } from "@/lib/queries"
import type { Overview } from "@/lib/types"

export function DashboardPage() {
  const now = new Date()
  const today = now.getDate()
  const { data: overview, isLoading } = useOverview()

  return (
    <div className="space-y-14">
      <FrontPage overview={overview} today={today} now={now} />
      <MarketSection />
      <AgendaSection />

      <section>
        <SectionHeader
          kicker="Hesap defteri"
          title={format(now, "MMMM yyyy", { locale: tr })}
          description="Gelirin, giderin ve harcama alışkanlıkların."
          action={<SampleDataButton overview={overview} />}
        />

        {isLoading || !overview ? (
          <Skeleton className="h-32" />
        ) : !overview.hasTransactions ? (
          <EmptyState />
        ) : (
          <div className="space-y-10">
            <KpiCards overview={overview} today={today} />

            <div className="grid gap-10 lg:grid-cols-12 lg:gap-0 lg:divide-x lg:divide-rule">
              <Column title="Nakit akışı" note="Aylık gelir, gider ve net" className="lg:col-span-7 lg:pr-8">
                <CashflowChart months={overview.lastTwelveMonths} />
              </Column>
              <Column title="Para nereye gitti?" note="Bu ayın giderleri, kategoriye göre" className="lg:col-span-5 lg:pl-8">
                <CategoryBreakdown categories={overview.expenseByCategory} />
              </Column>
            </div>

            <div className="grid gap-10 border-t border-rule pt-8 lg:grid-cols-12 lg:gap-0 lg:divide-x lg:divide-rule">
              <Column title="Harcama temposu" note="Bu ayın birikimli gideri, geçen ayla aynı günlerde" className="lg:col-span-7 lg:pr-8">
                <SpendingPaceChart curve={overview.spendingCurve} today={today} />
              </Column>
              <RecentTransactions className="lg:col-span-5 lg:pl-8" />
            </div>
          </div>
        )}
      </section>
    </div>
  )
}

// Ön sayfa: solda manşet haberi, sağda "günün rakamları".
function FrontPage({ overview, today, now }: { overview?: Overview; today: number; now: Date }) {
  const { data: quotes, dataUpdatedAt } = useMarket()
  const headline = buildHeadline(quotes)
  const paragraph = buildMarketParagraph(quotes, isBistOpen(now))
  const deck = buildDeck(overview, today)

  return (
    <div className="grid gap-10 lg:grid-cols-12 lg:gap-0 lg:divide-x lg:divide-rule">
      <motion.article
        className="lg:col-span-8 lg:pr-10"
        initial={{ opacity: 0, y: 6 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.5 }}
      >
        <div className="kicker text-brand">
          Günün manşeti{dataUpdatedAt ? ` · ${formatTime(new Date(dataUpdatedAt).toISOString())} itibarıyla` : ""}
        </div>
        <h2 className="headline mt-3 text-4xl text-balance sm:text-5xl xl:text-[3.6rem]">{headline}</h2>
        {deck && <p className="deck mt-4 text-xl leading-snug text-muted-foreground text-pretty">{deck}</p>}
        {paragraph && (
          <p className="drop-cap mt-6 max-w-[68ch] border-t border-rule pt-5 text-[15px] leading-relaxed text-pretty">{paragraph}</p>
        )}
      </motion.article>

      <aside className="lg:col-span-4 lg:pl-8">
        <div className="kicker border-b border-ink pb-2">Günün rakamları</div>
        <div className="divide-y divide-rule">
          {quotes ? quotes.map((q) => <QuoteLine key={q.symbol} quote={q} />) : <Skeleton className="mt-3 h-64" />}
        </div>
        <p className="mt-3 text-[11px] text-muted-foreground italic">
          Borsa ve emtia ~15 dk gecikmeli. Kaynak: Yahoo Finance.
        </p>
        <WatchlistMini />
      </aside>
    </div>
  )
}

// Gündem: son önemli KAP bildirimleri ve haber bandından seçmeler.
function AgendaSection() {
  const { data: disclosures } = useDisclosures("important", 1)
  const { data: news } = useNews(10)
  const { data: ipo } = useIpoBoard()
  const lastApproval = ipo?.approved[0]
  const ipoSteps = ipo?.kapActivity.length ?? 0

  return (
    <section>
      <SectionHeader
        kicker="Gündem"
        title="KAP'tan ve haber bandından"
        action={
          <Link to="/haberler" className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground">
            Tüm gündem <ArrowRight className="size-3.5" />
          </Link>
        }
      />
      <div className="grid gap-10 lg:grid-cols-12 lg:gap-0 lg:divide-x lg:divide-rule">
        <div className="lg:col-span-7 lg:pr-8">
          <div className="kicker mb-1 text-muted-foreground">Önemli bildirimler · bugün</div>
          {disclosures ? <DisclosureList items={disclosures.slice(0, 7)} compact /> : <Skeleton className="h-64" />}
        </div>
        <div className="lg:col-span-5 lg:pl-8">
          <div className="kicker mb-1 text-muted-foreground">Haber bandı</div>
          {news ? <NewsWire items={news.slice(0, 8)} /> : <Skeleton className="h-64" />}
        </div>
      </div>
      {ipo && (
        <Link
          to="/halka-arz"
          className="mt-6 flex flex-wrap items-baseline gap-x-3 gap-y-1 border-y border-rule py-2.5 text-sm hover:bg-accent/40"
        >
          <span className="kicker text-brand">Halka arz</span>
          <span>
            <span className="font-mono tabular">{ipo.inReview.length}</span> başvuru SPK incelemesinde
          </span>
          <span className="text-muted-foreground">·</span>
          <span>{lastApproval ? `Son onay: ${lastApproval.company} (bülten ${lastApproval.approvalBulletinNo})` : "Son bültenlerde yeni onay yok"}</span>
          <span className="text-muted-foreground">·</span>
          <span>KAP'ta son 30 günde <span className="font-mono tabular">{ipoSteps}</span> halka arz adımı</span>
          <ArrowRight className="ml-auto size-3.5 self-center text-muted-foreground" />
        </Link>
      )}
    </section>
  )
}

// Ön sayfada takip listesinin kısa dökümü.
function WatchlistMini() {
  const { data: watchlist } = useWatchlist()
  const withQuotes = watchlist?.filter((w) => w.quote !== null) ?? []

  return (
    <div className="mt-8">
      <div className="kicker flex items-baseline justify-between border-b border-ink pb-2">
        Takip listem
        <Link to="/piyasalar" className="normal-case tracking-normal text-muted-foreground hover:text-foreground">
          {withQuotes.length > 0 ? "Borsa sayfası →" : "Liste oluştur →"}
        </Link>
      </div>
      {withQuotes.length === 0 ? (
        <p className="py-3 text-xs text-muted-foreground italic">Henüz menkul eklemedin. Hisse, kripto ya da döviz ekleyebilirsin.</p>
      ) : (
        <div className="divide-y divide-rule">
          {withQuotes.map((w) => (
            <QuoteLine key={w.instrumentId} quote={{ ...w.quote!, name: w.name }} />
          ))}
        </div>
      )}
    </div>
  )
}

function Column({ title, note, className, children }: { title: string; note: string; className?: string; children: React.ReactNode }) {
  return (
    <div className={className}>
      <h3 className="headline text-xl">{title}</h3>
      <p className="mb-4 text-xs text-muted-foreground italic">{note}</p>
      {children}
    </div>
  )
}

function RecentTransactions({ className }: { className?: string }) {
  const { data: transactions } = useTransactions()
  const recent = transactions?.slice(0, 7) ?? []

  return (
    <div className={className}>
      <div className="flex items-baseline justify-between">
        <h3 className="headline text-xl">Son kayıtlar</h3>
        <Link to="/islemler" className="inline-flex items-center gap-1 text-xs text-muted-foreground hover:text-foreground">
          Tüm defter <ArrowRight className="size-3" />
        </Link>
      </div>
      <p className="mb-2 text-xs text-muted-foreground italic">En son eklenen gelir ve giderler</p>
      <div className="divide-y divide-rule">
        {recent.map((t) => (
          <TransactionRow key={t.id} transaction={t} showDate />
        ))}
      </div>
    </div>
  )
}

function EmptyState() {
  const { openNewTransaction } = useAppActions()
  const { load } = useSampleData()

  return (
    <div className="mx-auto max-w-xl py-10 text-center">
      <h3 className="headline text-3xl">Defterin henüz boş</h3>
      <p className="deck mt-3 text-lg text-muted-foreground">
        İlk gelir ya da giderini yaz; grafikler kendiliğinden dolsun. Önce nasıl göründüğünü merak ediyorsan son altı ayın örnek
        kayıtlarıyla deneyebilirsin.
      </p>
      <div className="mt-6 flex flex-wrap justify-center gap-2">
        <Button onClick={() => openNewTransaction()}>
          <Plus /> İlk kaydı ekle
        </Button>
        <Button variant="outline" onClick={() => load.mutate()} disabled={load.isPending}>
          <Database /> Örnek kayıtlarla dene
        </Button>
      </div>
    </div>
  )
}

function SampleDataButton({ overview }: { overview?: Overview }) {
  const { clear } = useSampleData()
  if (!overview?.hasSampleData) return null
  return (
    <Button variant="ghost" size="sm" className="text-muted-foreground" onClick={() => clear.mutate()} disabled={clear.isPending}>
      <Trash2 /> Örnek kayıtları temizle
    </Button>
  )
}
