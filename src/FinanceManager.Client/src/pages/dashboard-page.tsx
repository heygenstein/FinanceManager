import { format } from "date-fns"
import { tr } from "date-fns/locale"
import { ArrowRight, Database, Plus, Sparkles, Trash2 } from "lucide-react"
import { motion } from "motion/react"
import { Link } from "react-router"
import { CashflowChart } from "@/components/dashboard/cashflow-chart"
import { CategoryBreakdown } from "@/components/dashboard/category-breakdown"
import { KpiCards } from "@/components/dashboard/kpi-cards"
import { MarketSection, SectionHeading } from "@/components/dashboard/market-section"
import { SpendingPaceChart } from "@/components/dashboard/spending-pace-chart"
import { useAppActions } from "@/components/layout/app-actions"
import { TransactionRow } from "@/components/transactions/transaction-row"
import { Button } from "@/components/ui/button"
import { Card, CardAction, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card"
import { Skeleton } from "@/components/ui/skeleton"
import { formatTRY, greeting, percentChange } from "@/lib/format"
import { useOverview, useSampleData, useTransactions } from "@/lib/queries"
import type { Overview } from "@/lib/types"

export function DashboardPage() {
  const now = new Date()
  const today = now.getDate()
  const { data: overview, isLoading } = useOverview()

  return (
    <div className="space-y-10">
      <Hero overview={overview} today={today} now={now} />
      <MarketSection />

      <section className="space-y-4">
        <SectionHeading
          title={`Kişisel finans · ${format(now, "MMMM yyyy", { locale: tr })}`}
          description="Gelir, gider ve harcama alışkanlıkların"
          action={<SampleDataButton overview={overview} />}
        />

        {isLoading || !overview ? (
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            {Array.from({ length: 4 }).map((_, i) => <Skeleton key={i} className="h-[124px] rounded-2xl" />)}
          </div>
        ) : !overview.hasTransactions ? (
          <EmptyState />
        ) : (
          <>
            <KpiCards overview={overview} today={today} />

            <div className="grid gap-4 xl:grid-cols-5">
              <Card className="surface rounded-2xl xl:col-span-3">
                <CardHeader>
                  <CardTitle>Nakit akışı</CardTitle>
                  <CardDescription>Aylık gelir, gider ve net</CardDescription>
                </CardHeader>
                <CardContent>
                  <CashflowChart months={overview.lastTwelveMonths} />
                </CardContent>
              </Card>

              <Card className="surface rounded-2xl xl:col-span-2">
                <CardHeader>
                  <CardTitle>Harcama dağılımı</CardTitle>
                  <CardDescription>Bu ayın giderleri, kategoriye göre</CardDescription>
                </CardHeader>
                <CardContent>
                  <CategoryBreakdown categories={overview.expenseByCategory} />
                </CardContent>
              </Card>
            </div>

            <div className="grid gap-4 xl:grid-cols-5">
              <Card className="surface rounded-2xl xl:col-span-3">
                <CardHeader>
                  <CardTitle>Harcama temposu</CardTitle>
                  <CardDescription>Bu ayın birikimli gideri, geçen ayla aynı günlerde</CardDescription>
                </CardHeader>
                <CardContent>
                  <SpendingPaceChart curve={overview.spendingCurve} today={today} />
                </CardContent>
              </Card>

              <RecentTransactions />
            </div>
          </>
        )}
      </section>
    </div>
  )
}

// Karşılama: tarih + bir cümlelik durum özeti.
function Hero({ overview, today, now }: { overview?: Overview; today: number; now: Date }) {
  const summary = overview?.hasTransactions ? buildSummary(overview, today) : null

  return (
    <motion.div initial={{ opacity: 0, y: 8 }} animate={{ opacity: 1, y: 0 }} transition={{ duration: 0.4 }}>
      <div className="text-sm text-muted-foreground">{format(now, "d MMMM yyyy, EEEE", { locale: tr })}</div>
      <h1 className="mt-1 bg-gradient-to-br from-foreground to-foreground/60 bg-clip-text text-3xl font-semibold tracking-tight text-transparent sm:text-4xl">
        {greeting(now)}.
      </h1>
      {summary && (
        <p className="mt-2 flex max-w-2xl items-start gap-2 text-[15px] text-muted-foreground">
          <Sparkles className="mt-0.5 size-4 shrink-0 text-brand" />
          <span>{summary}</span>
        </p>
      )}
    </motion.div>
  )
}

function buildSummary(overview: Overview, today: number) {
  const spent = overview.currentMonth.expense
  const previous = overview.spendingCurve.find((p) => p.day === today)?.previous ?? null
  const change = previous ? percentChange(spent, previous) : null

  let text = `Bu ay şimdiye kadar ${formatTRY(spent)} harcadın`
  if (change !== null && Math.abs(change) >= 1)
    text += `; geçen ayın aynı dönemine göre %${Math.abs(change).toLocaleString("tr-TR", { maximumFractionDigits: 0 })} ${change < 0 ? "daha az" : "daha fazla"}`
  text += "."
  const top = overview.expenseByCategory[0]
  if (top && spent > 0) text += ` En büyük kalem: ${top.categoryName} (${formatTRY(top.total)}).`
  return text
}

function RecentTransactions() {
  const { data: transactions } = useTransactions()
  const recent = transactions?.slice(0, 6) ?? []

  return (
    <Card className="surface rounded-2xl xl:col-span-2">
      <CardHeader>
        <CardTitle>Son işlemler</CardTitle>
        <CardDescription>En son eklenen kayıtlar</CardDescription>
        <CardAction>
          <Button variant="ghost" size="sm" asChild>
            <Link to="/islemler">
              Tümü <ArrowRight />
            </Link>
          </Button>
        </CardAction>
      </CardHeader>
      <CardContent className="space-y-0.5">
        {recent.map((t) => (
          <TransactionRow key={t.id} transaction={t} showDate />
        ))}
      </CardContent>
    </Card>
  )
}

function EmptyState() {
  const { openNewTransaction } = useAppActions()
  const { load } = useSampleData()

  return (
    <div className="surface relative overflow-hidden rounded-2xl px-6 py-14 text-center">
      <div className="pointer-events-none absolute inset-0 bg-[radial-gradient(ellipse_at_center,var(--glow),transparent_70%)]" />
      <div className="relative mx-auto max-w-md">
        <div className="mx-auto mb-4 grid size-12 place-items-center rounded-2xl bg-brand/15 text-brand">
          <Sparkles className="size-6" />
        </div>
        <h3 className="text-lg font-semibold">Henüz işlem yok</h3>
        <p className="mt-1 text-sm text-muted-foreground">
          İlk gelir ya da giderini ekle; grafikler kendiliğinden dolacak. Önce nasıl göründüğünü merak ediyorsan son 6 aylık örnek verilerle deneyebilirsin.
        </p>
        <div className="mt-6 flex flex-wrap justify-center gap-2">
          <Button onClick={() => openNewTransaction()}>
            <Plus /> İlk işlemi ekle
          </Button>
          <Button variant="outline" onClick={() => load.mutate()} disabled={load.isPending}>
            <Database /> Örnek verilerle dene
          </Button>
        </div>
      </div>
    </div>
  )
}

function SampleDataButton({ overview }: { overview?: Overview }) {
  const { clear } = useSampleData()
  if (!overview?.hasSampleData) return null
  return (
    <Button variant="ghost" size="sm" className="text-muted-foreground" onClick={() => clear.mutate()} disabled={clear.isPending}>
      <Trash2 /> Örnek verileri temizle
    </Button>
  )
}
