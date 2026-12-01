import { Trash2 } from "lucide-react"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { categoryStyle } from "@/lib/categories"
import { formatShortDate, formatTRY } from "@/lib/format"
import type { Transaction } from "@/lib/types"
import { cn } from "@/lib/utils"

export function CategoryIcon({ name, className }: { name: string; className?: string }) {
  const style = categoryStyle(name)
  return (
    <span
      className={cn("grid size-9 shrink-0 place-items-center rounded-xl", className)}
      style={{ background: `color-mix(in oklch, ${style.color} 14%, transparent)`, color: style.color }}
    >
      <style.icon className="size-4" />
    </span>
  )
}

export function TransactionRow({
  transaction: t,
  showDate,
  onDelete,
}: {
  transaction: Transaction
  showDate?: boolean
  onDelete?: (t: Transaction) => void
}) {
  const income = t.type === "Income"
  return (
    <div className="group flex items-center gap-3 rounded-xl px-2 py-2 transition-colors hover:bg-muted/40">
      <CategoryIcon name={t.categoryName} />
      <div className="min-w-0 flex-1">
        <div className="flex items-center gap-2">
          <span className="truncate text-sm font-medium">{t.description}</span>
          {t.isSample && (
            <Badge variant="outline" className="h-4.5 px-1.5 text-[10px] font-normal text-muted-foreground">
              örnek
            </Badge>
          )}
        </div>
        <div className="text-xs text-muted-foreground">
          {t.categoryName}
          {showDate && <> · {formatShortDate(t.date)}</>}
        </div>
      </div>
      <div className={cn("font-mono text-sm font-medium tabular", income ? "text-positive" : "text-foreground")}>
        {income ? "+" : "−"}
        {formatTRY(t.amount)}
      </div>
      {onDelete && (
        <Button
          variant="ghost"
          size="icon-sm"
          aria-label="Sil"
          onClick={() => onDelete(t)}
          className="text-muted-foreground opacity-0 transition-opacity group-hover:opacity-100 hover:text-negative focus-visible:opacity-100"
        >
          <Trash2 />
        </Button>
      )}
    </div>
  )
}
