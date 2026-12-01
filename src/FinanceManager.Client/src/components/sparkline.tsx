import { useId, useMemo } from "react"
import { cn } from "@/lib/utils"

// Hafif, bağımlılıksız mini grafik: SVG path + renk geçişli dolgu.
// Önceki kapanış seviyesini kesik çizgiyle gösterir; fiyatın bunun üstünde mi altında mı olduğu bir bakışta okunur.
export function Sparkline({
  values,
  baseline,
  positive,
  className,
  strokeWidth = 1.75,
}: {
  values: number[]
  baseline?: number
  positive: boolean
  className?: string
  strokeWidth?: number
}) {
  const id = useId()
  const width = 200
  const height = 60

  const geometry = useMemo(() => {
    if (values.length < 2) return null
    const all = baseline !== undefined ? [...values, baseline] : values
    // En küçük dikey aralık fiyatın %0,5'i: gün içinde %0,1 oynayan bir kur,
    // tüm yüksekliğe yayılıp uçurum gibi görünmesin (ölçek yanıltmasın).
    const mid = (Math.min(...all) + Math.max(...all)) / 2
    const spread = Math.max(Math.max(...all) - Math.min(...all), Math.abs(mid) * 0.005)
    const min = mid - spread / 2
    const max = mid + spread / 2
    const range = max - min || 1
    const pad = 4
    const x = (i: number) => (i / (values.length - 1)) * width
    const y = (v: number) => pad + (1 - (v - min) / range) * (height - pad * 2)

    const line = values.map((v, i) => `${i === 0 ? "M" : "L"}${x(i).toFixed(2)},${y(v).toFixed(2)}`).join(" ")
    return {
      line,
      area: `${line} L${width},${height} L0,${height} Z`,
      baselineY: baseline !== undefined ? y(baseline) : null,
      last: { x: x(values.length - 1), y: y(values[values.length - 1]) },
    }
  }, [values, baseline])

  if (!geometry) return <div className={cn("h-full w-full", className)} />

  const color = positive ? "var(--positive)" : "var(--negative)"

  return (
    <svg viewBox={`0 0 ${width} ${height}`} preserveAspectRatio="none" className={cn("h-full w-full overflow-visible", className)} aria-hidden>
      <defs>
        <linearGradient id={id} x1="0" x2="0" y1="0" y2="1">
          <stop offset="0%" stopColor={color} stopOpacity={0.28} />
          <stop offset="100%" stopColor={color} stopOpacity={0} />
        </linearGradient>
      </defs>
      {geometry.baselineY !== null && (
        <line
          x1={0}
          x2={width}
          y1={geometry.baselineY}
          y2={geometry.baselineY}
          stroke="currentColor"
          strokeOpacity={0.25}
          strokeDasharray="3 4"
          vectorEffect="non-scaling-stroke"
        />
      )}
      <path d={geometry.area} fill={`url(#${id})`} />
      <path
        d={geometry.line}
        fill="none"
        stroke={color}
        strokeWidth={strokeWidth}
        strokeLinejoin="round"
        strokeLinecap="round"
        vectorEffect="non-scaling-stroke"
      />
    </svg>
  )
}
