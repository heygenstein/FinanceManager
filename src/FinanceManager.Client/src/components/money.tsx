import NumberFlow, { type Format } from "@number-flow/react"
import { cn } from "@/lib/utils"

const tryFormat: Format = { style: "currency", currency: "TRY", minimumFractionDigits: 2, maximumFractionDigits: 2 }

// Değer değiştiğinde rakamlar kayarak (odometre gibi) yeni değere geçer.
export function Money({ value, className }: { value: number; className?: string }) {
  return <NumberFlow value={value} format={tryFormat} locales="tr-TR" className={cn("tabular", className)} />
}

export function AnimatedNumber({ value, format, className }: { value: number; format?: Format; className?: string }) {
  return <NumberFlow value={value} format={format} locales="tr-TR" className={cn("tabular", className)} />
}

// Gazete borsa sayfalarındaki gibi: ▲ %1,79 / ▼ %1,03. Rozet yok, sadece renkli mürekkep.
// goodWhenUp=false giderler için: gider artışı kırmızı görünür.
export function Delta({
  value,
  goodWhenUp = true,
  className,
}: {
  value: number | null
  goodWhenUp?: boolean
  className?: string
}) {
  if (value === null || !Number.isFinite(value)) return null

  const flat = Math.abs(value) < 0.005
  const up = value > 0
  const good = flat ? null : up === goodWhenUp

  return (
    <span
      className={cn(
        "inline-flex items-baseline gap-1 font-mono text-xs font-medium tabular",
        good === null && "text-muted-foreground",
        good === true && "text-positive",
        good === false && "text-negative",
        className,
      )}
    >
      <span className="text-[0.8em]">{flat ? "■" : up ? "▲" : "▼"}</span>
      <NumberFlow
        value={Math.abs(value) / 100}
        format={{ style: "percent", minimumFractionDigits: 2, maximumFractionDigits: 2 }}
        locales="tr-TR"
      />
    </span>
  )
}
