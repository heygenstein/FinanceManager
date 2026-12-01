import { format, parseISO } from "date-fns"
import { tr } from "date-fns/locale"
import { Plus, ReceiptText, Search, X } from "lucide-react"
import { AnimatePresence, motion } from "motion/react"
import { useMemo, useState } from "react"
import { useAppActions } from "@/components/layout/app-actions"
import { Money } from "@/components/money"
import { TransactionRow } from "@/components/transactions/transaction-row"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select"
import { Skeleton } from "@/components/ui/skeleton"
import { ToggleGroup, ToggleGroupItem } from "@/components/ui/toggle-group"
import { formatDayHeading, formatTRY } from "@/lib/format"
import { useCategories, useDeleteTransaction, useTransactions } from "@/lib/queries"
import type { Transaction, TransactionType } from "@/lib/types"
import { cn } from "@/lib/utils"

type TypeFilter = "all" | TransactionType

export function TransactionsPage() {
  const { data: transactions, isLoading } = useTransactions()
  const { data: categories = [] } = useCategories()
  const remove = useDeleteTransaction()
  const { openNewTransaction } = useAppActions()

  const [search, setSearch] = useState("")
  const [type, setType] = useState<TypeFilter>("all")
  const [categoryId, setCategoryId] = useState("all")
  const [month, setMonth] = useState("all")

  // Filtre seçeneği olarak sadece kayıt bulunan aylar.
  const months = useMemo(
    () => [...new Set((transactions ?? []).map((t) => t.date.slice(0, 7)))].sort().reverse(),
    [transactions],
  )

  const filtered = useMemo(() => {
    const q = search.trim().toLocaleLowerCase("tr-TR")
    return (transactions ?? []).filter(
      (t) =>
        (type === "all" || t.type === type) &&
        (categoryId === "all" || t.categoryId === Number(categoryId)) &&
        (month === "all" || t.date.startsWith(month)) &&
        (q === "" || t.description.toLocaleLowerCase("tr-TR").includes(q) || t.categoryName.toLocaleLowerCase("tr-TR").includes(q)),
    )
  }, [transactions, search, type, categoryId, month])

  // Banka uygulamalarındaki gibi güne göre grupla; her günün net toplamı başlıkta.
  const groups = useMemo(() => {
    const map = new Map<string, Transaction[]>()
    for (const t of filtered) map.set(t.date, [...(map.get(t.date) ?? []), t])
    return [...map.entries()]
  }, [filtered])

  const income = filtered.filter((t) => t.type === "Income").reduce((s, t) => s + t.amount, 0)
  const expense = filtered.filter((t) => t.type === "Expense").reduce((s, t) => s + t.amount, 0)
  const hasFilter = search !== "" || type !== "all" || categoryId !== "all" || month !== "all"

  const resetFilters = () => {
    setSearch("")
    setType("all")
    setCategoryId("all")
    setMonth("all")
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Gelir ve Giderler</h1>
          <p className="text-sm text-muted-foreground">Tüm kayıtların; filtrele, ara, sil.</p>
        </div>
        <Button onClick={() => openNewTransaction()}>
          <Plus /> Yeni işlem
        </Button>
      </div>

      {/* Filtrelenen kayıtların özeti */}
      <div className="grid gap-4 sm:grid-cols-3">
        <Stat label="Gelir" value={income} className="text-positive" />
        <Stat label="Gider" value={expense} className="text-negative" />
        <Stat label="Net" value={income - expense} hint={`${filtered.length} işlem`} />
      </div>

      <div className="surface flex flex-wrap items-center gap-2 rounded-2xl p-2">
        <div className="relative min-w-52 flex-1">
          <Search className="pointer-events-none absolute top-1/2 left-2.5 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Açıklama veya kategori ara…" className="border-0 bg-transparent pl-8 shadow-none focus-visible:ring-0 dark:bg-transparent" />
        </div>

        <ToggleGroup type="single" value={type} onValueChange={(v) => v && setType(v as TypeFilter)} variant="outline" size="sm">
          <ToggleGroupItem value="all">Tümü</ToggleGroupItem>
          <ToggleGroupItem value="Income">Gelir</ToggleGroupItem>
          <ToggleGroupItem value="Expense">Gider</ToggleGroupItem>
        </ToggleGroup>

        <Select value={categoryId} onValueChange={setCategoryId}>
          <SelectTrigger size="sm" className="w-40">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Tüm kategoriler</SelectItem>
            {categories
              .filter((c) => type === "all" || c.type === type)
              .map((c) => (
                <SelectItem key={c.id} value={String(c.id)}>
                  {c.name}
                </SelectItem>
              ))}
          </SelectContent>
        </Select>

        <Select value={month} onValueChange={setMonth}>
          <SelectTrigger size="sm" className="w-40">
            <SelectValue />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Tüm aylar</SelectItem>
            {months.map((m) => (
              <SelectItem key={m} value={m}>
                {format(parseISO(`${m}-01`), "MMMM yyyy", { locale: tr })}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>

        {hasFilter && (
          <Button variant="ghost" size="sm" onClick={resetFilters} className="text-muted-foreground">
            <X /> Temizle
          </Button>
        )}
      </div>

      {isLoading ? (
        <div className="space-y-2">
          {Array.from({ length: 6 }).map((_, i) => <Skeleton key={i} className="h-14 rounded-xl" />)}
        </div>
      ) : groups.length === 0 ? (
        <div className="surface grid place-items-center rounded-2xl px-6 py-16 text-center">
          <ReceiptText className="mb-3 size-8 text-muted-foreground" />
          <div className="font-medium">{hasFilter ? "Bu filtreyle eşleşen işlem yok" : "Henüz işlem yok"}</div>
          <p className="mt-1 text-sm text-muted-foreground">
            {hasFilter ? "Filtreleri temizleyip tekrar deneyin." : "Sağ üstteki “Yeni işlem” ile ilk kaydını ekle."}
          </p>
        </div>
      ) : (
        <div className="space-y-5">
          <AnimatePresence initial={false}>
            {groups.map(([date, items]) => {
              const dayNet = items.reduce((s, t) => s + (t.type === "Income" ? t.amount : -t.amount), 0)
              return (
                <motion.section key={date} layout initial={{ opacity: 0 }} animate={{ opacity: 1 }} exit={{ opacity: 0 }}>
                  <div className="mb-1.5 flex items-center justify-between px-2 text-xs font-medium text-muted-foreground">
                    <span>{formatDayHeading(date)}</span>
                    <span className={cn("font-mono tabular", dayNet >= 0 ? "text-positive" : "")}>
                      {dayNet >= 0 ? "+" : "−"}
                      {formatTRY(Math.abs(dayNet))}
                    </span>
                  </div>
                  <div className="surface rounded-2xl p-1.5">
                    <AnimatePresence initial={false}>
                      {items.map((t) => (
                        <motion.div key={t.id} layout initial={{ opacity: 0, height: 0 }} animate={{ opacity: 1, height: "auto" }} exit={{ opacity: 0, height: 0 }}>
                          <TransactionRow transaction={t} onDelete={(tx) => remove.mutate(tx)} />
                        </motion.div>
                      ))}
                    </AnimatePresence>
                  </div>
                </motion.section>
              )
            })}
          </AnimatePresence>
        </div>
      )}
    </div>
  )
}

function Stat({ label, value, hint, className }: { label: string; value: number; hint?: string; className?: string }) {
  return (
    <div className="surface rounded-2xl p-4">
      <div className="flex items-center justify-between text-sm text-muted-foreground">
        {label}
        {hint && <span className="text-xs">{hint}</span>}
      </div>
      <div className={cn("mt-1.5 font-mono text-xl font-semibold tracking-tight", className)}>
        <Money value={value} />
      </div>
    </div>
  )
}
