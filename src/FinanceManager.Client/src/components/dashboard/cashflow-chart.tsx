import { Bar, CartesianGrid, ComposedChart, Line, XAxis, YAxis } from "recharts"
import { ChartContainer, ChartLegend, ChartLegendContent, ChartTooltip, ChartTooltipContent, type ChartConfig } from "@/components/ui/chart"
import { formatTRY, formatTRYCompact, monthLabel, monthLongLabel } from "@/lib/format"
import type { MonthlyTotals } from "@/lib/types"

const config = {
  income: { label: "Gelir", color: "var(--chart-2)" },
  expense: { label: "Gider", color: "var(--chart-5)" },
  net: { label: "Net", color: "var(--chart-1)" },
} satisfies ChartConfig

// Aylık nakit akışı: gelir/gider sütunları + net çizgisi.
export function CashflowChart({ months }: { months: MonthlyTotals[] }) {
  // Baştaki boş ayları at (en az 6 ay kalsın): veri girilmeye başlanmadan önceki aylar grafiği boş göstermesin.
  const firstWithData = months.findIndex((m) => m.income > 0 || m.expense > 0)
  const start = firstWithData === -1 ? months.length - 6 : Math.min(firstWithData, months.length - 6)
  const data = months.slice(Math.max(0, start)).map((m) => ({ ...m, label: monthLabel(m.year, m.month) }))

  return (
    <ChartContainer config={config} className="aspect-auto h-[280px] w-full">
      <ComposedChart data={data} margin={{ top: 8, right: 4, left: 4, bottom: 0 }} barGap={4}>
        <CartesianGrid vertical={false} strokeDasharray="3 6" />
        <XAxis dataKey="label" tickLine={false} axisLine={false} tickMargin={8} />
        <YAxis tickLine={false} axisLine={false} width={64} tickFormatter={(v: number) => formatTRYCompact(v)} />
        <ChartTooltip
          cursor={{ fill: "var(--muted)", opacity: 0.4 }}
          content={
            <ChartTooltipContent
              labelFormatter={(_, payload) => {
                const p = payload?.[0]?.payload as MonthlyTotals | undefined
                return p ? monthLongLabel(p.year, p.month) : ""
              }}
              formatter={(value, name) => (
                <div className="flex w-full items-center justify-between gap-4">
                  <span className="flex items-center gap-1.5 text-muted-foreground">
                    <span className="size-2 rounded-[2px]" style={{ background: `var(--color-${name})` }} />
                    {config[name as keyof typeof config]?.label}
                  </span>
                  <span className="font-mono tabular text-foreground">{formatTRY(Number(value))}</span>
                </div>
              )}
            />
          }
        />
        <ChartLegend content={<ChartLegendContent />} />
        {/* fill düz renk olmalı: alttaki gösterge (legend) kutucukları da bu rengi kullanır. */}
        <Bar dataKey="income" fill="var(--color-income)" fillOpacity={0.85} radius={[6, 6, 2, 2]} maxBarSize={28} />
        <Bar dataKey="expense" fill="var(--color-expense)" fillOpacity={0.85} radius={[6, 6, 2, 2]} maxBarSize={28} />
        <Line dataKey="net" type="monotone" stroke="var(--color-net)" strokeWidth={2.5} dot={{ r: 3, fill: "var(--background)", strokeWidth: 2 }} activeDot={{ r: 5 }} />
      </ComposedChart>
    </ChartContainer>
  )
}
