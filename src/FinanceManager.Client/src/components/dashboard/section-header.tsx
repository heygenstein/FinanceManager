import type { ReactNode } from "react"
import { cn } from "@/lib/utils"

// Gazete bölüm başlığı: kalın üst çizgi, küçük bölüm adı (kicker) ve serif başlık.
export function SectionHeader({
  kicker,
  title,
  description,
  action,
  className,
}: {
  kicker: string
  title: string
  description?: string
  action?: ReactNode
  className?: string
}) {
  return (
    <div className={cn("rule-thick mb-5 flex flex-wrap items-end justify-between gap-x-6 gap-y-2 pt-2", className)}>
      <div>
        <div className="kicker text-brand">{kicker}</div>
        <h2 className="headline mt-1 text-3xl">{title}</h2>
        {description && <p className="deck mt-1 text-muted-foreground">{description}</p>}
      </div>
      {action}
    </div>
  )
}
