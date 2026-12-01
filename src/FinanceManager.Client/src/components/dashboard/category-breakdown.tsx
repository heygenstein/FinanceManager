import { motion } from "motion/react"
import { useState } from "react"
import { Cell, Label, Pie, PieChart } from "recharts"
import { ChartContainer, type ChartConfig } from "@/components/ui/chart"
import { categoryStyle } from "@/lib/categories"
import { formatTRY, formatTRYCompact } from "@/lib/format"
import type { CategoryTotal } from "@/lib/types"
import { cn } from "@/lib/utils"

// Bu ayın giderlerinin kategorilere dağılımı: halka grafik + oran çubuklu liste.
export function CategoryBreakdown({ categories }: { categories: CategoryTotal[] }) {
  const [active, setActive] = useState<number | null>(null)
  const total = categories.reduce((sum, c) => sum + c.total, 0)
  const config = Object.fromEntries(
    categories.map((c) => [c.categoryName, { label: c.categoryName, color: categoryStyle(c.categoryName).color }]),
  ) satisfies ChartConfig

  if (categories.length === 0)
    return <div className="grid h-[240px] place-items-center text-sm text-muted-foreground">Bu ay henüz gider yok.</div>

  const shown = active === null ? null : categories[active]

  return (
    <div className="grid items-center gap-6 sm:grid-cols-[200px_1fr]">
      <ChartContainer config={config} className="mx-auto aspect-square h-[200px]">
        <PieChart>
          <Pie
            data={categories}
            dataKey="total"
            nameKey="categoryName"
            innerRadius={66}
            outerRadius={92}
            paddingAngle={2}
            cornerRadius={4}
            strokeWidth={0}
            onMouseEnter={(_, index) => setActive(index)}
            onMouseLeave={() => setActive(null)}
          >
            {categories.map((c, i) => (
              <Cell
                key={c.categoryId}
                fill={categoryStyle(c.categoryName).color}
                opacity={active === null || active === i ? 1 : 0.35}
                style={{ transition: "opacity 200ms" }}
              />
            ))}
            <Label
              content={({ viewBox }) => {
                if (!viewBox || !("cx" in viewBox)) return null
                const { cx, cy } = viewBox as { cx: number; cy: number }
                return (
                  <text x={cx} y={cy} textAnchor="middle" dominantBaseline="middle">
                    <tspan x={cx} y={cy - 8} className="fill-muted-foreground text-xs">
                      {shown ? shown.categoryName : "Toplam"}
                    </tspan>
                    <tspan x={cx} y={cy + 12} className="fill-foreground font-mono text-base font-semibold">
                      {formatTRYCompact(shown ? shown.total : total)}
                    </tspan>
                  </text>
                )
              }}
            />
          </Pie>
        </PieChart>
      </ChartContainer>

      <ul className="space-y-3">
        {categories.map((c, i) => {
          const style = categoryStyle(c.categoryName)
          const share = total === 0 ? 0 : (c.total / total) * 100
          return (
            <li
              key={c.categoryId}
              onMouseEnter={() => setActive(i)}
              onMouseLeave={() => setActive(null)}
              className={cn("transition-opacity", active !== null && active !== i && "opacity-50")}
            >
              <div className="mb-1 flex items-center gap-2 text-sm">
                <span className="grid size-6 place-items-center rounded-md" style={{ background: `color-mix(in oklch, ${style.color} 16%, transparent)`, color: style.color }}>
                  <style.icon className="size-3.5" />
                </span>
                <span className="flex-1">{c.categoryName}</span>
                <span className="font-mono text-xs tabular text-muted-foreground">%{share.toLocaleString("tr-TR", { maximumFractionDigits: 1 })}</span>
                <span className="w-24 text-right font-mono tabular">{formatTRY(c.total)}</span>
              </div>
              <div className="h-1.5 overflow-hidden rounded-full bg-muted">
                <motion.div
                  className="h-full rounded-full"
                  style={{ background: style.color }}
                  initial={{ width: 0 }}
                  animate={{ width: `${share}%` }}
                  transition={{ duration: 0.8, delay: 0.1 + i * 0.05, ease: "easeOut" }}
                />
              </div>
            </li>
          )
        })}
      </ul>
    </div>
  )
}
