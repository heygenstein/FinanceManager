import NumberFlow, { type Format } from "@number-flow/react"
import { ArrowDownRight, ArrowUpRight, Minus } from "lucide-react"
import { cn } from "@/lib/utils"

const tryFormat: Format = { style: "currency", currency: "TRY", minimumFractionDigits: 2, maximumFractionDigits: 2 }

// Değer değiştiğinde rakamlar kayarak (odometre gibi) yeni değere geçer.
export function Money({ value, className, compact }: { value: number; className?: string; compact?: boolean }) {
  const format: Format = compact
    ? { style: "currency", currency: "TRY", notation: "compact", maximumFractionDigits: 1 }
    : tryFormat
  return <NumberFlow value={value} format={format} locales="tr-TR" className={cn("tabular", className)} />
}

export function AnimatedNumber({ value, format, className }: { value: number; format?: Format; className?: string }) {
  return <NumberFlow value={value} format={format} locales="tr-TR" className={cn("tabular", className)} />
}

// Yüzde değişim rozeti. "goodWhenUp=false" giderler için: gider artışı kırmızı görünür.
export function Delta({
  value,
  goodWhenUp = true,
  className,
  size = "sm",
}: {
  value: number | null
  goodWhenUp?: boolean
  className?: string
  size?: "sm" | "xs"
}) {
  if (value === null || !Number.isFinite(value)) return null

  const flat = Math.abs(value) < 0.005
  const up = value > 0
  const good = flat ? null : up === goodWhenUp
  const Icon = flat ? Minus : up ? ArrowUpRight : ArrowDownRight

  return (
    <span
      className={cn(
        "inline-flex items-center gap-0.5 rounded-md font-medium tabular",
        size === "sm" ? "px-1.5 py-0.5 text-xs" : "px-1 py-px text-[11px]",
        good === null && "bg-muted text-muted-foreground",
        good === true && "bg-positive/12 text-positive",
        good === false && "bg-negative/12 text-negative",
        className,
      )}
    >
      <Icon className={size === "sm" ? "size-3.5" : "size-3"} strokeWidth={2.5} />
      <NumberFlow
        value={Math.abs(value) / 100}
        format={{ style: "percent", minimumFractionDigits: 2, maximumFractionDigits: 2 }}
        locales="tr-TR"
      />
    </span>
  )
}
