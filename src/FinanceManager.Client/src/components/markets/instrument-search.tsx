import { Loader2, Plus, Search } from "lucide-react"
import { useEffect, useRef, useState } from "react"
import { toast } from "sonner"
import { assetLabels } from "@/components/market/quote-card"
import { useAddToWatchlist, useInstrumentSearch } from "@/lib/queries"
import { cn } from "@/lib/utils"

// Yazdıkça arar (300 ms bekleyerek), sonuca tıklayınca takip listesine ekler.
// Sembolü biliyorsan doğrudan yazıp Enter'a basabilirsin (ör. THYAO.IS).
export function InstrumentSearch({ onAdded }: { onAdded?: (symbol: string) => void }) {
  const [text, setText] = useState("")
  const [query, setQuery] = useState("")
  const [open, setOpen] = useState(false)
  const box = useRef<HTMLDivElement>(null)
  const { data: results, isFetching } = useInstrumentSearch(query)
  const add = useAddToWatchlist()

  // Debounce: her tuşta değil, yazmayı bırakınca ara.
  useEffect(() => {
    const id = setTimeout(() => setQuery(text.trim()), 300)
    return () => clearTimeout(id)
  }, [text])

  // Dışarı tıklanınca listeyi kapat.
  useEffect(() => {
    const onClick = (e: MouseEvent) => !box.current?.contains(e.target as Node) && setOpen(false)
    document.addEventListener("mousedown", onClick)
    return () => document.removeEventListener("mousedown", onClick)
  }, [])

  const addSymbol = (symbol: string, name?: string) =>
    add.mutate(symbol, {
      onSuccess: () => {
        toast.success(`${name ?? symbol} takip listesine eklendi`, { description: "Geçmiş fiyatları da kaydedildi." })
        setText("")
        setOpen(false)
        onAdded?.(symbol)
      },
      onError: (error) => toast.error(error.message),
    })

  return (
    <div ref={box} className="relative">
      <label className="flex items-center gap-2 border-b border-ink/40 pb-1.5 focus-within:border-ink">
        {add.isPending ? <Loader2 className="size-4 animate-spin text-muted-foreground" /> : <Search className="size-4 text-muted-foreground" />}
        <input
          value={text}
          onChange={(e) => {
            setText(e.target.value)
            setOpen(true)
          }}
          onFocus={() => setOpen(true)}
          onKeyDown={(e) => {
            if (e.key === "Enter" && text.trim()) addSymbol(results?.[0]?.symbol ?? text.trim(), results?.[0]?.name)
            if (e.key === "Escape") setOpen(false)
          }}
          placeholder="Menkul ekle: aselsan, THYAO.IS, bitcoin, altın…"
          className="w-full bg-transparent text-sm outline-none placeholder:text-muted-foreground/70"
          disabled={add.isPending}
        />
        {isFetching && <span className="text-xs text-muted-foreground italic">aranıyor…</span>}
      </label>

      {open && query.length >= 2 && results && (
        <div className="absolute inset-x-0 top-full z-30 mt-1 border border-ink bg-popover shadow-[4px_4px_0_0_var(--rule)]">
          {results.length === 0 ? (
            <div className="px-3 py-3 text-sm text-muted-foreground italic">“{query}” için sonuç yok. Sembolü tam yazıp Enter'a basabilirsin.</div>
          ) : (
            results.slice(0, 8).map((r) => (
              <button
                key={r.symbol}
                onClick={() => addSymbol(r.symbol, r.name)}
                className={cn("group flex w-full items-baseline gap-3 border-b border-rule px-3 py-2 text-left last:border-b-0 hover:bg-accent")}
              >
                <span className="w-24 shrink-0 font-mono text-xs font-medium">{r.symbol}</span>
                <span className="flex-1 truncate text-sm">{r.name}</span>
                <span className="kicker text-[10px] text-muted-foreground">
                  {assetLabels[r.assetClass]} · {r.exchange}
                </span>
                <Plus className="size-3.5 self-center text-muted-foreground opacity-0 group-hover:opacity-100" />
              </button>
            ))
          )}
        </div>
      )}
    </div>
  )
}
