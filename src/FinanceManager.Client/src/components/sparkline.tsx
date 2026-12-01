import { useId, useMemo } from "react"
import { cn } from "@/lib/utils"

// Baskı tarzı mini grafik: ince mürekkep çizgisi, önceki kapanış seviyesinde noktalı çizgi
// ve çizginin altında dolgu yerine ince tarama (hatching). Son fiyat küçük bir noktayla işaretlenir.
export function Sparkline({
  values,
  baseline,
  positive,
  className,
  strokeWidth = 1.4,
  hatch = true,
}: {
  values: number[]
  baseline?: number
  positive: boolean
  className?: string
  strokeWidth?: number
  hatch?: boolean
}) {
  const id = useId().replace(/:/g, "")
  const width = 200
  const height = 60

  const geometry = useMemo(() => {
    if (values.length < 2) return null
    const all = baseline !== undefined ? [...values, baseline] : values
    // En küçük dikey aralık fiyatın %0,5'i: gün içinde %0,1 oynayan bir kur uçurum gibi görünmesin.
    const mid = (Math.min(...all) + Math.max(...all)) / 2
    const spread = Math.max(Math.max(...all) - Math.min(...all), Math.abs(mid) * 0.005)
    const min = mid - spread / 2
    const range = spread || 1
    const pad = 5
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
        <pattern id={`h${id}`} width="4" height="4" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
          <line x1="0" y1="0" x2="0" y2="4" stroke={color} strokeWidth="0.9" strokeOpacity="0.35" />
        </pattern>
      </defs>
      {hatch && <path d={geometry.area} fill={`url(#h${id})`} />}
      {geometry.baselineY !== null && (
        <line
          x1={0}
          x2={width}
          y1={geometry.baselineY}
          y2={geometry.baselineY}
          stroke="var(--ink)"
          strokeOpacity={0.45}
          strokeDasharray="1 3"
          vectorEffect="non-scaling-stroke"
        />
      )}
      <path d={geometry.line} fill="none" stroke={color} strokeWidth={strokeWidth} strokeLinejoin="round" vectorEffect="non-scaling-stroke" />
    </svg>
  )
}
