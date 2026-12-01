import { motion } from "motion/react"
import { AnimatedNumber, Delta, Money } from "@/components/money"
import { formatTRY, percentChange } from "@/lib/format"
import type { Overview } from "@/lib/types"
import { cn } from "@/lib/utils"

// Bu ayın dört temel rakamı, gazete sütunları gibi dikey ayraçlarla.
// Not: ay başında "geçen ayın tamamı" ile kıyaslamak yanıltıcı olur (ayın 1'inde gider hep %99 düşük görünür).
// Bu yüzden gider, geçen ayın AYNI GÜNÜNE kadarki gideriyle kıyaslanır.
export function KpiCards({ overview, today }: { overview: Overview; today: number }) {
  const { currentMonth, previousMonth, spendingCurve, savingsRate } = overview
  const previousSamePeriodExpense = spendingCurve.find((p) => p.day === today)?.previous ?? null

  const figures = [
    {
      label: "Gelir",
      value: <Money value={currentMonth.income} />,
      note: <>Geçen ay {formatTRY(previousMonth.income)}</>,
    },
    {
      label: "Gider",
      value: <Money value={currentMonth.expense} />,
      note: (
        <span className="inline-flex flex-wrap items-baseline gap-x-1.5">
          {previousSamePeriodExpense !== null && (
            <Delta value={percentChange(currentMonth.expense, previousSamePeriodExpense)} goodWhenUp={false} />
          )}
          geçen ayın aynı dönemine göre
        </span>
      ),
    },
    {
      label: "Net",
      value: <Money value={currentMonth.net} className={cn(currentMonth.net < 0 && "text-negative")} />,
      note: <>Geçen ay {formatTRY(previousMonth.net)}</>,
    },
    {
      label: "Tasarruf oranı",
      value: <AnimatedNumber value={savingsRate / 100} format={{ style: "percent", maximumFractionDigits: 1 }} />,
      note: <SavingsBar value={savingsRate} />,
    },
  ]

  return (
    <div className="grid grid-cols-2 gap-y-6 border-b border-rule pb-6 lg:grid-cols-4 lg:divide-x lg:divide-rule">
      {figures.map((f, i) => (
        <motion.div
          key={f.label}
          initial={{ opacity: 0 }}
          animate={{ opacity: 1 }}
          transition={{ delay: 0.06 * i }}
          className="pr-4 lg:px-6 lg:first:pl-0 lg:last:pr-0"
        >
          <div className="kicker text-muted-foreground">{f.label}</div>
          <div className="mt-2 font-mono text-2xl font-medium tracking-tight sm:text-[1.75rem]">{f.value}</div>
          <div className="mt-1.5 text-xs text-muted-foreground">{f.note}</div>
        </motion.div>
      ))}
    </div>
  )
}

// Tasarruf oranı: taranmış (hatched) bir cetvel. Gelirin harcanmayan kısmı.
function SavingsBar({ value }: { value: number }) {
  const clamped = Math.max(0, Math.min(100, value))
  return (
    <div className="space-y-1">
      <div className="relative h-2 border border-ink/40">
        <motion.div
          className="absolute inset-y-0 left-0"
          style={{ background: "repeating-linear-gradient(135deg, var(--ink) 0 1.5px, transparent 1.5px 4px)" }}
          initial={{ width: 0 }}
          animate={{ width: `${clamped}%` }}
          transition={{ duration: 1, ease: "easeOut" }}
        />
      </div>
      <div>Gelirin harcanmayan kısmı</div>
    </div>
  )
}
