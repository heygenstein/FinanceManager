import { Area, AreaChart, CartesianGrid, ReferenceDot, ReferenceLine, XAxis, YAxis } from "recharts"
import { ChartContainer, ChartTooltip, ChartTooltipContent, type ChartConfig } from "@/components/ui/chart"
import { formatTRY, formatTRYCompact } from "@/lib/format"
import type { SpendingCurvePoint } from "@/lib/types"

const config = {
  current: { label: "Bu ay", color: "var(--chart-1)" },
  previous: { label: "Geçen ay", color: "var(--chart-7)" },
} satisfies ChartConfig

// Ay içi harcama temposu: bu ayın birikimli gideri, geçen ayın aynı günlerine göre nerede?
export function SpendingPaceChart({ curve, today }: { curve: SpendingCurvePoint[]; today: number }) {
  const current = curve.find((p) => p.day === today)?.current ?? null
  const previous = curve.find((p) => p.day === today)?.previous ?? null

  return (
    <div>
      <div className="mb-3 flex flex-wrap gap-x-6 gap-y-1 text-sm">
        <LegendValue color="var(--chart-1)" label="Bu ay (bugüne kadar)" value={current} />
        <LegendValue color="var(--chart-7)" label="Geçen ay (aynı gün)" value={previous} dashed />
      </div>
      <ChartContainer config={config} className="aspect-auto h-[220px] w-full">
        <AreaChart data={curve} margin={{ top: 20, right: 12, left: 4, bottom: 0 }}>
          <defs>
            <linearGradient id="fill-current" x1="0" x2="0" y1="0" y2="1">
              <stop offset="0%" stopColor="var(--color-current)" stopOpacity={0.4} />
              <stop offset="100%" stopColor="var(--color-current)" stopOpacity={0} />
            </linearGradient>
          </defs>
          <CartesianGrid vertical={false} strokeDasharray="3 6" />
          <XAxis dataKey="day" tickLine={false} axisLine={false} tickMargin={8} interval={4} />
          <YAxis tickLine={false} axisLine={false} width={64} tickFormatter={(v: number) => formatTRYCompact(v)} />
          <ReferenceLine
            x={today}
            stroke="var(--color-current)"
            strokeDasharray="2 4"
            strokeOpacity={0.7}
            label={{ value: "Bugün", position: "top", fill: "var(--muted-foreground)", fontSize: 11 }}
          />
          <ChartTooltip
            content={
              <ChartTooltipContent
                labelFormatter={(_, payload) => `Ayın ${payload?.[0]?.payload?.day}. günü`}
                formatter={(value, name) => (
                  <div className="flex w-full items-center justify-between gap-4">
                    <span className="text-muted-foreground">{config[name as keyof typeof config]?.label}</span>
                    <span className="font-mono tabular text-foreground">{formatTRY(Number(value))}</span>
                  </div>
                )}
              />
            }
          />
          <Area dataKey="previous" type="monotone" stroke="var(--color-previous)" strokeWidth={1.5} strokeDasharray="4 4" fill="none" />
          <Area dataKey="current" type="monotone" stroke="var(--color-current)" strokeWidth={2.5} fill="url(#fill-current)" activeDot={{ r: 4 }} />
          {/* Bugünün noktası: ay başında çizgi tek noktadan ibaretken de görünür olsun. */}
          {current !== null && (
            <ReferenceDot x={today} y={current} r={5} fill="var(--color-current)" stroke="var(--background)" strokeWidth={2} />
          )}
        </AreaChart>
      </ChartContainer>
    </div>
  )
}

function LegendValue({ color, label, value, dashed }: { color: string; label: string; value: number | null; dashed?: boolean }) {
  return (
    <div className="flex items-center gap-2">
      <span className="h-0.5 w-4 rounded-full" style={{ background: dashed ? `repeating-linear-gradient(90deg, ${color} 0 3px, transparent 3px 6px)` : color }} />
      <span className="text-muted-foreground">{label}</span>
      <span className="font-mono tabular">{value === null ? "—" : formatTRY(value)}</span>
    </div>
  )
}
