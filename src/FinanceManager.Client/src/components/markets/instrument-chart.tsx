import { format, parseISO } from "date-fns"
import { tr } from "date-fns/locale"
import { useState } from "react"
import { Area, AreaChart, CartesianGrid, ReferenceLine, XAxis, YAxis } from "recharts"
import { Delta } from "@/components/money"
import { ChartContainer, ChartTooltip, ChartTooltipContent, type ChartConfig } from "@/components/ui/chart"
import { Skeleton } from "@/components/ui/skeleton"
import { formatPrice } from "@/lib/format"
import { usePriceHistory } from "@/lib/queries"
import type { ChartRange } from "@/lib/types"
import { cn } from "@/lib/utils"

const ranges: { value: ChartRange; label: string }[] = [
  { value: "1M", label: "1 ay" },
  { value: "3M", label: "3 ay" },
  { value: "6M", label: "6 ay" },
  { value: "1Y", label: "1 yıl" },
  { value: "5Y", label: "5 yıl" },
]

const config = { close: { label: "Kapanış", color: "var(--ink)" } } satisfies ChartConfig

// Seçili menkulün kapanış grafiği; veriler veritabanındaki günlük fiyat geçmişinden gelir.
export function InstrumentChart({ symbol }: { symbol: string }) {
  const [range, setRange] = useState<ChartRange>("1Y")
  const { data, isLoading, isError, isPlaceholderData } = usePriceHistory(symbol, range)

  const up = (data?.changePercent ?? 0) >= 0
  const color = up ? "var(--positive)" : "var(--negative)"
  const currency = data?.assetClass === "Index" ? "" : (data?.currency ?? "")
  const first = data?.points[0]?.close
  const dateFormat = range === "5Y" ? "MMM yy" : range === "1M" ? "d MMM" : "MMM"

  return (
    <div>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <div className="kicker text-muted-foreground">{symbol}</div>
          <h3 className="headline mt-1 text-3xl">{data?.name ?? "…"}</h3>
        </div>
        <div className="flex gap-4 text-sm">
          {ranges.map((r) => (
            <button
              key={r.value}
              onClick={() => setRange(r.value)}
              className={cn(
                "border-b-2 pb-0.5 transition-colors",
                range === r.value ? "border-ink font-medium" : "border-transparent text-muted-foreground hover:text-foreground",
              )}
            >
              {r.label}
            </button>
          ))}
        </div>
      </div>

      {data && (
        <div className="mt-3 flex flex-wrap gap-x-8 gap-y-1 border-y border-rule py-2 text-sm">
          <Stat label="Dönem değişimi"><Delta value={data.changePercent} className="text-sm" /></Stat>
          <Stat label="En yüksek">{data.high !== null ? formatPrice(data.high, currency) : "—"}</Stat>
          <Stat label="En düşük">{data.low !== null ? formatPrice(data.low, currency) : "—"}</Stat>
          <Stat label="Gün sayısı">{data.points.length}</Stat>
        </div>
      )}

      <div className={cn("mt-4 transition-opacity", isPlaceholderData && "opacity-50")}>
        {isLoading ? (
          <Skeleton className="h-[300px]" />
        ) : isError || !data || data.points.length < 2 ? (
          <p className="deck py-16 text-center text-muted-foreground">Bu menkul için fiyat geçmişi bulunamadı.</p>
        ) : (
          <ChartContainer config={config} className="aspect-auto h-[300px] w-full">
            <AreaChart data={data.points} margin={{ top: 8, right: 8, left: 4, bottom: 0 }}>
              <defs>
                <pattern id="hatch-history" width="5" height="5" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
                  <line x1="0" y1="0" x2="0" y2="5" stroke={color} strokeWidth="0.8" strokeOpacity="0.4" />
                </pattern>
              </defs>
              <CartesianGrid vertical={false} stroke="var(--rule)" strokeDasharray="1 3" />
              <XAxis
                dataKey="date"
                tickLine={false}
                axisLine={{ stroke: "var(--ink)" }}
                tickMargin={8}
                minTickGap={40}
                tick={{ fill: "var(--muted-foreground)", fontSize: 11 }}
                tickFormatter={(d: string) => format(parseISO(d), dateFormat, { locale: tr })}
              />
              <YAxis
                orientation="right"
                domain={["auto", "auto"]}
                tickLine={false}
                axisLine={false}
                width={72}
                tick={{ fill: "var(--muted-foreground)", fontSize: 11 }}
                tickFormatter={(v: number) => formatPrice(v, "")}
              />
              {first !== undefined && <ReferenceLine y={first} stroke="var(--ink)" strokeOpacity={0.5} strokeDasharray="1 3" />}
              <ChartTooltip
                content={
                  <ChartTooltipContent
                    labelFormatter={(_, payload) => {
                      const d = payload?.[0]?.payload?.date as string | undefined
                      return d ? format(parseISO(d), "d MMMM yyyy, EEEE", { locale: tr }) : ""
                    }}
                    formatter={(value) => <span className="font-mono tabular">{formatPrice(Number(value), currency)}</span>}
                  />
                }
              />
              <Area dataKey="close" type="linear" stroke={color} strokeWidth={1.6} fill="url(#hatch-history)" activeDot={{ r: 3.5 }} isAnimationActive={false} />
            </AreaChart>
          </ChartContainer>
        )}
      </div>
      <p className="mt-2 text-[11px] text-muted-foreground italic">
        Noktalı yatay çizgi dönem başındaki kapanışı gösterir. Günlük kapanışlar; kaynak Yahoo Finance.
      </p>
    </div>
  )
}

function Stat({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <span className="inline-flex items-baseline gap-2">
      <span className="text-xs text-muted-foreground">{label}</span>
      <span className="font-mono tabular">{children}</span>
    </span>
  )
}
