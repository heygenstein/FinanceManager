import { Bar, CartesianGrid, ComposedChart, Line, XAxis, YAxis } from "recharts"
import { ChartContainer, ChartTooltip, ChartTooltipContent, type ChartConfig } from "@/components/ui/chart"
import { formatTRY, formatTRYCompact, monthLabel, monthLongLabel } from "@/lib/format"
import type { MonthlyTotals } from "@/lib/types"

const config = {
  income: { label: "Gelir", color: "var(--ink)" },
  expense: { label: "Gider", color: "var(--negative)" },
  net: { label: "Net", color: "var(--brand)" },
} satisfies ChartConfig

// Aylık nakit akışı, baskı grafiği gibi: gelir dolu mürekkep, gider taramalı, net lacivert çizgi.
export function CashflowChart({ months }: { months: MonthlyTotals[] }) {
  // Baştaki boş ayları at (en az 6 ay kalsın): veri girilmeye başlanmadan önceki aylar grafiği boş göstermesin.
  const firstWithData = months.findIndex((m) => m.income > 0 || m.expense > 0)
  const start = firstWithData === -1 ? months.length - 6 : Math.min(firstWithData, months.length - 6)
  const data = months.slice(Math.max(0, start)).map((m) => ({ ...m, label: monthLabel(m.year, m.month) }))

  return (
    <div>
      <Legend />
      <ChartContainer config={config} className="aspect-auto h-[260px] w-full">
        <ComposedChart data={data} margin={{ top: 8, right: 4, left: 4, bottom: 0 }} barGap={3}>
          <defs>
            <pattern id="hatch-expense" width="5" height="5" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
              <rect width="5" height="5" fill="var(--negative)" fillOpacity={0.08} />
              <line x1="0" y1="0" x2="0" y2="5" stroke="var(--negative)" strokeWidth="1.6" />
            </pattern>
          </defs>
          <CartesianGrid vertical={false} stroke="var(--rule)" strokeDasharray="1 3" />
          <XAxis dataKey="label" tickLine={false} axisLine={{ stroke: "var(--ink)" }} tickMargin={8} tick={{ fill: "var(--muted-foreground)", fontSize: 12 }} />
          <YAxis tickLine={false} axisLine={false} width={60} tick={{ fill: "var(--muted-foreground)", fontSize: 11 }} tickFormatter={(v: number) => formatTRYCompact(v)} />
          <ChartTooltip
            cursor={{ fill: "var(--ink)", opacity: 0.05 }}
            content={
              <ChartTooltipContent
                labelFormatter={(_, payload) => {
                  const p = payload?.[0]?.payload as MonthlyTotals | undefined
                  return p ? monthLongLabel(p.year, p.month) : ""
                }}
                formatter={(value, name) => (
                  <div className="flex w-full items-center justify-between gap-4">
                    <span className="text-muted-foreground">{config[name as keyof typeof config]?.label}</span>
                    <span className="font-mono tabular text-foreground">{formatTRY(Number(value))}</span>
                  </div>
                )}
              />
            }
          />
          <Bar dataKey="income" fill="var(--ink)" fillOpacity={0.88} maxBarSize={26} />
          <Bar dataKey="expense" fill="url(#hatch-expense)" stroke="var(--negative)" strokeWidth={1} maxBarSize={26} />
          <Line dataKey="net" type="linear" stroke="var(--brand)" strokeWidth={2} dot={{ r: 3, fill: "var(--background)", stroke: "var(--brand)", strokeWidth: 1.5 }} activeDot={{ r: 4 }} />
        </ComposedChart>
      </ChartContainer>
    </div>
  )
}

function Legend() {
  return (
    <div className="mb-2 flex flex-wrap gap-x-5 gap-y-1 text-xs text-muted-foreground">
      <span className="inline-flex items-center gap-1.5">
        <span className="inline-block size-3 bg-ink/90" /> Gelir
      </span>
      <span className="inline-flex items-center gap-1.5">
        <span className="inline-block size-3 border border-negative" style={{ background: "repeating-linear-gradient(135deg, var(--negative) 0 1.5px, transparent 1.5px 4px)" }} /> Gider
      </span>
      <span className="inline-flex items-center gap-1.5">
        <span className="inline-block h-0.5 w-4 bg-brand" /> Net
      </span>
    </div>
  )
}
