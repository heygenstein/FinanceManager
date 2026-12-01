import { Area, AreaChart, CartesianGrid, ReferenceDot, ReferenceLine, XAxis, YAxis } from "recharts"
import { ChartContainer, ChartTooltip, ChartTooltipContent, type ChartConfig } from "@/components/ui/chart"
import { formatTRY, formatTRYCompact } from "@/lib/format"
import type { SpendingCurvePoint } from "@/lib/types"

const config = {
  current: { label: "Bu ay", color: "var(--brand)" },
  previous: { label: "Geçen ay", color: "var(--muted-foreground)" },
} satisfies ChartConfig

// Ay içi harcama temposu: bu ayın birikimli gideri, geçen ayın aynı günlerine göre nerede?
export function SpendingPaceChart({ curve, today }: { curve: SpendingCurvePoint[]; today: number }) {
  const current = curve.find((p) => p.day === today)?.current ?? null
  const previous = curve.find((p) => p.day === today)?.previous ?? null

  return (
    <div>
      <div className="mb-2 flex flex-wrap gap-x-6 gap-y-1 text-xs">
        <LegendValue label="Bu ay, bugüne kadar" value={current} color="var(--brand)" />
        <LegendValue label="Geçen ay, aynı gün" value={previous} color="var(--muted-foreground)" dashed />
      </div>
      <ChartContainer config={config} className="aspect-auto h-[220px] w-full">
        <AreaChart data={curve} margin={{ top: 20, right: 12, left: 4, bottom: 0 }}>
          <defs>
            <pattern id="hatch-current" width="5" height="5" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
              <line x1="0" y1="0" x2="0" y2="5" stroke="var(--brand)" strokeWidth="0.8" strokeOpacity="0.45" />
            </pattern>
          </defs>
          <CartesianGrid vertical={false} stroke="var(--rule)" strokeDasharray="1 3" />
          <XAxis dataKey="day" tickLine={false} axisLine={{ stroke: "var(--ink)" }} tickMargin={8} interval={4} tick={{ fill: "var(--muted-foreground)", fontSize: 12 }} />
          <YAxis tickLine={false} axisLine={false} width={60} tick={{ fill: "var(--muted-foreground)", fontSize: 11 }} tickFormatter={(v: number) => formatTRYCompact(v)} />
          <ReferenceLine x={today} stroke="var(--ink)" strokeDasharray="1 3" label={{ value: "bugün", position: "top", fill: "var(--muted-foreground)", fontSize: 11, fontStyle: "italic" }} />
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
          <Area dataKey="previous" type="stepAfter" stroke="var(--muted-foreground)" strokeWidth={1.2} strokeDasharray="3 3" fill="none" />
          <Area dataKey="current" type="stepAfter" stroke="var(--brand)" strokeWidth={2} fill="url(#hatch-current)" activeDot={{ r: 3.5 }} />
          {current !== null && <ReferenceDot x={today} y={current} r={4} fill="var(--brand)" stroke="var(--background)" strokeWidth={2} />}
        </AreaChart>
      </ChartContainer>
    </div>
  )
}

function LegendValue({ label, value, color, dashed }: { label: string; value: number | null; color: string; dashed?: boolean }) {
  return (
    <span className="inline-flex items-baseline gap-2">
      <span className="inline-block w-4 translate-y-[-3px] border-t-2" style={{ borderColor: color, borderStyle: dashed ? "dashed" : "solid" }} />
      <span className="text-muted-foreground">{label}</span>
      <span className="font-mono tabular">{value === null ? "—" : formatTRY(value)}</span>
    </span>
  )
}
