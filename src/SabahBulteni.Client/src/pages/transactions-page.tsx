import { format, parseISO } from "date-fns"
import { tr } from "date-fns/locale"
import { Plus, Search, X } from "lucide-react"
import { AnimatePresence, motion } from "motion/react"
import { useMemo, useState } from "react"
import { useAppActions } from "@/components/layout/app-actions"
import { Money } from "@/components/money"
import { TransactionRow } from "@/components/transactions/transaction-row"
import { Button } from "@/components/ui/button"
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select"
import { Skeleton } from "@/components/ui/skeleton"
import { formatDayHeading, formatTRY } from "@/lib/format"
import { useCategories, useDeleteTransaction, useTransactions } from "@/lib/queries"
import type { Transaction, TransactionType } from "@/lib/types"
import { cn } from "@/lib/utils"

type TypeFilter = "all" | TransactionType

const typeTabs: { value: TypeFilter; label: string }[] = [
  { value: "all", label: "Tümü" },
  { value: "Income", label: "Gelir" },
  { value: "Expense", label: "Gider" },
]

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

  // Güne göre grupla; her günün net toplamı başlıkta.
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
    <div className="space-y-8">
      <header className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <div className="kicker text-brand">Hesap defteri</div>
          <h1 className="headline mt-2 text-5xl">Tüm kayıtlar</h1>
          <p className="deck mt-2 text-lg text-muted-foreground">Gün gün, kuruşu kuruşuna.</p>
        </div>
        <Button onClick={() => openNewTransaction()}>
          <Plus /> Kayıt ekle
        </Button>
      </header>

      {/* Filtrelenen kayıtların toplamları */}
      <div className="grid grid-cols-3 border-y border-ink py-4 divide-x divide-rule">
        <Total label="Gelir" value={income} className="text-positive" />
        <Total label="Gider" value={expense} className="text-negative" />
        <Total label="Net" value={income - expense} note={`${filtered.length} kayıt`} />
      </div>

      {/* Filtreler: alt çizgili, kutusuz */}
      <div className="flex flex-wrap items-center gap-x-6 gap-y-3 border-b border-rule pb-3">
        <label className="flex min-w-56 flex-1 items-center gap-2 border-b border-ink/40 pb-1 focus-within:border-ink">
          <Search className="size-4 text-muted-foreground" />
          <input
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Açıklama veya kategori ara…"
            className="w-full bg-transparent text-sm outline-none placeholder:text-muted-foreground/70"
          />
        </label>

        <div className="flex items-center gap-4 text-sm">
          {typeTabs.map((tab) => (
            <button
              key={tab.value}
              onClick={() => setType(tab.value)}
              className={cn(
                "border-b-2 pb-0.5 transition-colors",
                type === tab.value ? "border-ink font-medium text-foreground" : "border-transparent text-muted-foreground hover:text-foreground",
              )}
            >
              {tab.label}
            </button>
          ))}
        </div>

        <Select value={categoryId} onValueChange={setCategoryId}>
          <SelectTrigger size="sm" className="w-40 border-0 border-b border-ink/40 bg-transparent px-0 shadow-none dark:bg-transparent">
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
          <SelectTrigger size="sm" className="w-40 border-0 border-b border-ink/40 bg-transparent px-0 shadow-none dark:bg-transparent">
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
        <Skeleton className="h-96" />
      ) : groups.length === 0 ? (
        <div className="py-16 text-center">
          <h2 className="headline text-2xl">{hasFilter ? "Bu filtreyle eşleşen kayıt yok" : "Defter henüz boş"}</h2>
          <p className="deck mt-2 text-muted-foreground">
            {hasFilter ? "Filtreleri temizleyip tekrar deneyin." : "“Kayıt ekle” ile ilk satırı yaz."}
          </p>
        </div>
      ) : (
        <div className="space-y-7">
          <AnimatePresence initial={false}>
            {groups.map(([date, items]) => {
              const dayNet = items.reduce((s, t) => s + (t.type === "Income" ? t.amount : -t.amount), 0)
              return (
                <motion.section key={date} layout initial={{ opacity: 0 }} animate={{ opacity: 1 }} exit={{ opacity: 0 }}>
                  <div className="flex items-baseline justify-between border-b border-ink pb-1">
                    <span className="kicker">{formatDayHeading(date)}</span>
                    <span className={cn("font-mono text-xs tabular", dayNet >= 0 ? "text-positive" : "text-muted-foreground")}>
                      gün: {dayNet >= 0 ? "+" : "−"}
                      {formatTRY(Math.abs(dayNet))}
                    </span>
                  </div>
                  <div className="divide-y divide-rule">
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

function Total({ label, value, note, className }: { label: string; value: number; note?: string; className?: string }) {
  return (
    <div className="px-4 first:pl-0">
      <div className="kicker flex items-baseline justify-between text-muted-foreground">
        {label}
        {note && <span className="normal-case tracking-normal">{note}</span>}
      </div>
      <div className={cn("mt-1.5 font-mono text-xl font-medium sm:text-2xl", className)}>
        <Money value={value} />
      </div>
    </div>
  )
}
