import { zodResolver } from "@hookform/resolvers/zod"
import { format, parseISO, subDays } from "date-fns"
import { tr } from "date-fns/locale"
import { CalendarDays, Loader2, TrendingDown, TrendingUp } from "lucide-react"
import { useEffect } from "react"
import { tr as dayPickerTr } from "react-day-picker/locale"
import { Controller, useForm, useWatch } from "react-hook-form"
import { toast } from "sonner"
import { z } from "zod"
import { useAppActions } from "@/components/layout/app-actions"
import { Button } from "@/components/ui/button"
import { Calendar } from "@/components/ui/calendar"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import { Input } from "@/components/ui/input"
import { Label } from "@/components/ui/label"
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover"
import { categoryStyle } from "@/lib/categories"
import { formatTRY, toIsoDate } from "@/lib/format"
import { useCategories, useCreateTransaction } from "@/lib/queries"
import type { TransactionType } from "@/lib/types"
import { cn } from "@/lib/utils"

// "1.234,56" gibi Türkçe yazılmış tutarı sayıya çevirir.
const parseAmount = (text: string) => Number(text.replace(/\s|₺/g, "").replace(/\./g, "").replace(",", "."))

// İstemci tarafı doğrulama: hızlı geri bildirim için. Asıl kurallar yine C# tarafında (TransactionService).
const schema = z.object({
  type: z.enum(["Income", "Expense"]),
  amount: z
    .string()
    .min(1, "Tutar girin")
    .refine((v) => Number.isFinite(parseAmount(v)) && parseAmount(v) > 0, "Tutar sıfırdan büyük olmalı"),
  categoryId: z.number({ error: "Kategori seçin" }).int().positive("Kategori seçin"),
  date: z.string(),
  description: z.string().trim().min(1, "Açıklama girin").max(200, "En fazla 200 karakter"),
})

type FormValues = z.infer<typeof schema>

export function TransactionDialog() {
  const { transactionDialog, closeNewTransaction } = useAppActions()
  const { data: categories = [] } = useCategories()
  const create = useCreateTransaction()

  const form = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: { type: "Expense", amount: "", categoryId: 0, date: toIsoDate(new Date()), description: "" },
  })

  const type = useWatch({ control: form.control, name: "type" })
  const amountText = useWatch({ control: form.control, name: "amount" })
  const filtered = categories.filter((c) => c.type === type)

  // Pencere her açıldığında formu sıfırla ve istenen türle başlat.
  useEffect(() => {
    if (transactionDialog.open)
      form.reset({ type: transactionDialog.type, amount: "", categoryId: 0, date: toIsoDate(new Date()), description: "" })
  }, [transactionDialog.open, transactionDialog.type, form])

  const switchType = (next: TransactionType) => {
    form.setValue("type", next)
    form.setValue("categoryId", 0)
  }

  const onSubmit = form.handleSubmit(async (values) => {
    try {
      await create.mutateAsync({
        type: values.type,
        amount: parseAmount(values.amount),
        categoryId: values.categoryId,
        date: values.date,
        description: values.description.trim(),
      })
      toast.success(values.type === "Income" ? "Gelir eklendi" : "Gider eklendi", {
        description: `${values.description.trim()} · ${formatTRY(parseAmount(values.amount))}`,
      })
      closeNewTransaction()
    } catch (error) {
      toast.error((error as Error).message)
    }
  })

  const parsed = parseAmount(amountText ?? "")
  const isIncome = type === "Income"

  return (
    <Dialog open={transactionDialog.open} onOpenChange={(open) => !open && closeNewTransaction()}>
      <DialogContent className="gap-0 overflow-hidden p-0 sm:max-w-[460px]">
        <form onSubmit={onSubmit}>
          {/* Üst bölüm: tür seçimi + büyük tutar alanı */}
          <div
            className={cn(
              "relative border-b border-border px-6 pt-6 pb-5 transition-colors duration-300",
              isIncome ? "bg-positive/[0.06]" : "bg-negative/[0.05]",
            )}
          >
            <DialogHeader className="mb-4 text-left">
              <DialogTitle>Yeni işlem</DialogTitle>
              <DialogDescription>Gelir veya gider kaydı ekleyin.</DialogDescription>
            </DialogHeader>

            <div className="mb-5 grid grid-cols-2 gap-1 rounded-lg bg-muted/60 p-1">
              {(["Expense", "Income"] as const).map((t) => (
                <button
                  key={t}
                  type="button"
                  onClick={() => switchType(t)}
                  className={cn(
                    "flex items-center justify-center gap-1.5 rounded-md py-1.5 text-sm font-medium transition-all",
                    type === t ? "bg-background text-foreground shadow-sm" : "text-muted-foreground hover:text-foreground",
                  )}
                >
                  {t === "Expense" ? <TrendingDown className="size-4 text-negative" /> : <TrendingUp className="size-4 text-positive" />}
                  {t === "Expense" ? "Gider" : "Gelir"}
                </button>
              ))}
            </div>

            <Label htmlFor="amount" className="text-xs text-muted-foreground">Tutar</Label>
            <div className="mt-1 flex items-baseline gap-1">
              <span className={cn("text-3xl font-semibold", isIncome ? "text-positive" : "text-negative")}>₺</span>
              <input
                id="amount"
                inputMode="decimal"
                autoComplete="off"
                autoFocus
                placeholder="0,00"
                {...form.register("amount")}
                className="w-full bg-transparent font-mono text-4xl font-semibold tracking-tight tabular outline-none placeholder:text-muted-foreground/40"
              />
            </div>
            <FieldError message={form.formState.errors.amount?.message} />
            {Number.isFinite(parsed) && parsed > 0 && (
              <div className="mt-1 text-xs text-muted-foreground tabular">{formatTRY(parsed)}</div>
            )}
          </div>

          <div className="space-y-5 px-6 py-5">
            <div>
              <Label className="mb-2 text-xs text-muted-foreground">Kategori</Label>
              <Controller
                control={form.control}
                name="categoryId"
                render={({ field }) => (
                  <div className="flex flex-wrap gap-2">
                    {filtered.map((c) => {
                      const style = categoryStyle(c.name)
                      const selected = field.value === c.id
                      return (
                        <button
                          key={c.id}
                          type="button"
                          onClick={() => field.onChange(c.id)}
                          className={cn(
                            "flex items-center gap-1.5 rounded-full border px-3 py-1.5 text-sm transition-all",
                            selected ? "border-transparent text-foreground" : "border-border text-muted-foreground hover:border-foreground/20 hover:text-foreground",
                          )}
                          style={selected ? { backgroundColor: `color-mix(in oklch, ${style.color} 22%, transparent)`, boxShadow: `inset 0 0 0 1px ${style.color}` } : undefined}
                        >
                          <style.icon className="size-3.5" style={{ color: style.color }} />
                          {c.name}
                        </button>
                      )
                    })}
                  </div>
                )}
              />
              <FieldError message={form.formState.errors.categoryId?.message} />
            </div>

            <div className="grid gap-4 sm:grid-cols-[1fr_auto]">
              <div>
                <Label htmlFor="description" className="mb-2 text-xs text-muted-foreground">Açıklama</Label>
                <Input id="description" placeholder={isIncome ? "Örn. Kasım maaşı" : "Örn. Haftalık market"} autoComplete="off" {...form.register("description")} />
                <FieldError message={form.formState.errors.description?.message} />
              </div>

              <div>
                <Label className="mb-2 text-xs text-muted-foreground">Tarih</Label>
                <Controller
                  control={form.control}
                  name="date"
                  render={({ field }) => (
                    <Popover>
                      <PopoverTrigger asChild>
                        <Button type="button" variant="outline" className="w-full justify-start gap-2 font-normal sm:w-40">
                          <CalendarDays className="size-4 text-muted-foreground" />
                          {format(parseISO(field.value), "d MMM yyyy", { locale: tr })}
                        </Button>
                      </PopoverTrigger>
                      <PopoverContent className="w-auto p-0" align="end">
                        <div className="flex gap-1 border-b border-border p-2">
                          <Button type="button" size="sm" variant="ghost" onClick={() => field.onChange(toIsoDate(new Date()))}>Bugün</Button>
                          <Button type="button" size="sm" variant="ghost" onClick={() => field.onChange(toIsoDate(subDays(new Date(), 1)))}>Dün</Button>
                        </div>
                        <Calendar
                          mode="single"
                          locale={dayPickerTr}
                          selected={parseISO(field.value)}
                          onSelect={(d) => d && field.onChange(toIsoDate(d))}
                          disabled={{ after: new Date() }}
                        />
                      </PopoverContent>
                    </Popover>
                  )}
                />
              </div>
            </div>
          </div>

          <DialogFooter className="border-t border-border bg-muted/30 px-6 py-4">
            <Button type="button" variant="ghost" onClick={closeNewTransaction}>Vazgeç</Button>
            <Button type="submit" disabled={create.isPending} className="min-w-28">
              {create.isPending && <Loader2 className="size-4 animate-spin" />}
              Kaydet
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}

function FieldError({ message }: { message?: string }) {
  if (!message) return null
  return <p className="mt-1.5 text-xs text-negative">{message}</p>
}
