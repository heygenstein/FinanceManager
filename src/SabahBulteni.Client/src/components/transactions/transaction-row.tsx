import { X } from "lucide-react"
import { categoryStyle } from "@/lib/categories"
import { formatShortDate, formatTRY } from "@/lib/format"
import type { Transaction } from "@/lib/types"
import { cn } from "@/lib/utils"

// Defter satırı: açıklama ........ tutar. Kategori küçük büyük harfle, renk sadece küçük bir kare.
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
  const style = categoryStyle(t.categoryName)

  return (
    <div className="group flex items-baseline gap-0 py-2">
      <span className="mr-2.5 inline-block size-2 shrink-0 translate-y-[-1px]" style={{ background: style.color }} />
      <div className="min-w-0">
        <span className="text-[15px]">{t.description}</span>
        <span className="kicker ml-2 text-[10px] text-muted-foreground">
          {t.categoryName}
          {showDate && <> · {formatShortDate(t.date)}</>}
          {t.isSample && <> · örnek</>}
        </span>
      </div>
      <span className="dot-leader" />
      <span className={cn("font-mono tabular", income ? "text-positive" : "")}>
        {income ? "+" : "−"}
        {formatTRY(t.amount)}
      </span>
      {onDelete && (
        <button
          aria-label="Sil"
          onClick={() => onDelete(t)}
          className="ml-2 self-center text-muted-foreground opacity-0 transition-opacity group-hover:opacity-100 hover:text-negative focus-visible:opacity-100"
        >
          <X className="size-3.5" />
        </button>
      )}
    </div>
  )
}
