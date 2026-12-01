import { motion } from "motion/react"
import { useState } from "react"
import { categoryStyle } from "@/lib/categories"
import { formatTRY } from "@/lib/format"
import type { CategoryTotal } from "@/lib/types"
import { cn } from "@/lib/utils"

// Bu ayın giderleri: halka grafik yerine gazete usulü tek bir %100 şerit ve noktalı çizgili döküm.
export function CategoryBreakdown({ categories }: { categories: CategoryTotal[] }) {
  const [active, setActive] = useState<number | null>(null)
  const total = categories.reduce((sum, c) => sum + c.total, 0)

  if (categories.length === 0) return <p className="deck py-10 text-center text-muted-foreground">Bu ay henüz gider yok.</p>

  return (
    <div>
      {/* %100 şerit: her kategori kendi tonu ve tarama yönüyle */}
      <div className="flex h-9 w-full border border-ink/70">
        {categories.map((c, i) => {
          const share = (c.total / total) * 100
          const color = categoryStyle(c.categoryName).color
          return (
            <motion.div
              key={c.categoryId}
              onMouseEnter={() => setActive(i)}
              onMouseLeave={() => setActive(null)}
              className={cn("h-full border-r border-background last:border-r-0 transition-opacity", active !== null && active !== i && "opacity-30")}
              style={{
                background: `repeating-linear-gradient(${i % 2 === 0 ? 135 : 45}deg, ${color} 0 2px, color-mix(in oklch, ${color} 25%, transparent) 2px 5px)`,
              }}
              initial={{ width: 0 }}
              animate={{ width: `${share}%` }}
              transition={{ duration: 0.9, delay: i * 0.05, ease: "easeOut" }}
              title={`${c.categoryName}: ${formatTRY(c.total)}`}
            />
          )
        })}
      </div>

      <div className="mt-1 flex justify-between font-mono text-[10px] text-muted-foreground">
        <span>%0</span>
        <span>%50</span>
        <span>%100</span>
      </div>

      <ul className="mt-4">
        {categories.map((c, i) => {
          const style = categoryStyle(c.categoryName)
          const share = (c.total / total) * 100
          return (
            <li
              key={c.categoryId}
              onMouseEnter={() => setActive(i)}
              onMouseLeave={() => setActive(null)}
              className={cn("flex items-baseline py-1.5 text-sm transition-opacity", active !== null && active !== i && "opacity-40")}
            >
              <span className="mr-2 inline-block size-2.5 translate-y-px" style={{ background: style.color }} />
              <span>{c.categoryName}</span>
              <span className="dot-leader" />
              <span className="w-14 text-right font-mono text-xs tabular text-muted-foreground">
                %{share.toLocaleString("tr-TR", { maximumFractionDigits: 1 })}
              </span>
              <span className="w-28 text-right font-mono tabular">{formatTRY(c.total)}</span>
            </li>
          )
        })}
        <li className="mt-1 flex items-baseline border-t border-ink pt-2 text-sm font-semibold">
          <span>Toplam</span>
          <span className="dot-leader" />
          <span className="w-28 text-right font-mono tabular">{formatTRY(total)}</span>
        </li>
      </ul>
    </div>
  )
}
