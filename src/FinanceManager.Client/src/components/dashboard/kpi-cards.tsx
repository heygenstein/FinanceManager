import { PiggyBank, TrendingDown, TrendingUp, Wallet } from "lucide-react"
import { motion } from "motion/react"
import { AnimatedNumber, Delta, Money } from "@/components/money"
import { formatTRY, percentChange } from "@/lib/format"
import type { Overview } from "@/lib/types"
import { cn } from "@/lib/utils"

// Bu ayın dört temel göstergesi.
// Not: ay başında "geçen ayın tamamı" ile kıyaslamak yanıltıcı olur (ayın 1'inde gider hep %99 düşük görünür).
// Bu yüzden gider, geçen ayın AYNI GÜNÜNE kadarki gideriyle kıyaslanır.
export function KpiCards({ overview, today }: { overview: Overview; today: number }) {
  const { currentMonth, previousMonth, spendingCurve, savingsRate } = overview
  const previousSamePeriodExpense = spendingCurve.find((p) => p.day === today)?.previous ?? null

  const cards = [
    {
      title: "Bu ay gelir",
      icon: TrendingUp,
      accent: "var(--positive)",
      value: <Money value={currentMonth.income} />,
      footer: <span>Geçen ay {formatTRY(previousMonth.income)}</span>,
    },
    {
      title: "Bu ay gider",
      icon: TrendingDown,
      accent: "var(--negative)",
      value: <Money value={currentMonth.expense} />,
      footer: (
        <span className="flex items-center gap-1.5">
          {previousSamePeriodExpense !== null && (
            <Delta value={percentChange(currentMonth.expense, previousSamePeriodExpense)} goodWhenUp={false} size="xs" />
          )}
          geçen ayın aynı dönemine göre
        </span>
      ),
    },
    {
      title: "Net nakit akışı",
      icon: Wallet,
      accent: "var(--brand)",
      value: <Money value={currentMonth.net} className={cn(currentMonth.net < 0 && "text-negative")} />,
      footer: <span>Geçen ay {formatTRY(previousMonth.net)}</span>,
    },
    {
      title: "Tasarruf oranı",
      icon: PiggyBank,
      accent: "var(--gold)",
      value: (
        <span className="flex items-center gap-3">
          <AnimatedNumber value={savingsRate / 100} format={{ style: "percent", maximumFractionDigits: 1 }} />
          <SavingsRing value={savingsRate} />
        </span>
      ),
      footer: <span>Gelirin harcanmayan kısmı</span>,
    },
  ]

  return (
    <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
      {cards.map((card, i) => (
        <motion.div
          key={card.title}
          initial={{ opacity: 0, y: 12 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ delay: 0.05 * i }}
          className="surface relative overflow-hidden rounded-2xl p-4"
        >
          <div className="pointer-events-none absolute inset-x-0 top-0 h-px" style={{ background: `linear-gradient(90deg, transparent, ${card.accent}, transparent)` }} />
          <div className="flex items-center gap-2 text-sm text-muted-foreground">
            <span className="grid size-7 place-items-center rounded-lg" style={{ background: `color-mix(in oklch, ${card.accent} 15%, transparent)`, color: card.accent }}>
              <card.icon className="size-4" />
            </span>
            {card.title}
          </div>
          <div className="mt-3 font-mono text-2xl font-semibold tracking-tight">{card.value}</div>
          <div className="mt-2 text-xs text-muted-foreground">{card.footer}</div>
        </motion.div>
      ))}
    </div>
  )
}

function SavingsRing({ value }: { value: number }) {
  const clamped = Math.max(0, Math.min(100, value))
  const r = 14
  const c = 2 * Math.PI * r
  return (
    <svg viewBox="0 0 36 36" className="size-8 -rotate-90" aria-hidden>
      <circle cx="18" cy="18" r={r} fill="none" stroke="currentColor" strokeOpacity={0.12} strokeWidth={4} />
      <motion.circle
        cx="18"
        cy="18"
        r={r}
        fill="none"
        stroke="var(--gold)"
        strokeWidth={4}
        strokeLinecap="round"
        strokeDasharray={c}
        initial={{ strokeDashoffset: c }}
        animate={{ strokeDashoffset: c * (1 - clamped / 100) }}
        transition={{ duration: 1.2, ease: "easeOut" }}
      />
    </svg>
  )
}
