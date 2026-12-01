import { format, parseISO } from "date-fns"
import { tr } from "date-fns/locale"
import { useState } from "react"
import { Delta } from "@/components/money"
import { Skeleton } from "@/components/ui/skeleton"
import { useTcmb } from "@/lib/queries"

const fmt = (v: number | null) =>
  v === null ? "—" : v.toLocaleString("tr-TR", { minimumFractionDigits: 4, maximumFractionDigits: 4 })

// TCMB gösterge niteliğindeki döviz kurları: resmî bülten, gazetedeki kur tablosu gibi.
export function TcmbTable() {
  const { data, isLoading } = useTcmb()
  const [showAll, setShowAll] = useState(false)

  if (isLoading) return <Skeleton className="h-72" />
  if (!data)
    return <p className="deck text-sm text-muted-foreground">Henüz bülten alınmadı. TCMB kurları her iş günü ~15:30'da yayımlanır.</p>

  const rows = showAll ? data.rates : data.rates.slice(0, 6)

  return (
    <div>
      <p className="mb-2 text-xs text-muted-foreground italic">
        {format(parseISO(data.date), "d MMMM yyyy, EEEE", { locale: tr })} tarihli bülten (Sayı {data.bulletinNo})
      </p>
      <table className="w-full text-sm">
        <thead>
          <tr className="kicker border-b border-ink text-left text-[10px] text-muted-foreground">
            <th className="py-1.5 font-semibold">Döviz</th>
            <th className="py-1.5 text-right font-semibold">Alış</th>
            <th className="py-1.5 text-right font-semibold">Satış</th>
            <th className="py-1.5 text-right font-semibold">Gün</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((r) => (
            <tr key={r.currencyCode} className="border-b border-rule">
              <td className="py-1.5">
                <span className="font-mono text-xs font-medium">{r.currencyCode}</span>
                <span className="ml-2 text-xs text-muted-foreground">
                  {r.unit > 1 && `${r.unit} `}
                  {r.name}
                </span>
              </td>
              <td className="py-1.5 text-right font-mono text-xs tabular">{fmt(r.forexBuying)}</td>
              <td className="py-1.5 text-right font-mono text-xs tabular">{fmt(r.forexSelling)}</td>
              <td className="py-1.5 text-right">
                <Delta value={r.changePercent} className="text-[11px]" />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <div className="mt-2 flex items-center justify-between text-xs text-muted-foreground">
        <span className="italic">Efektif (banknot) kurlar tam listede.</span>
        <button onClick={() => setShowAll((v) => !v)} className="underline-offset-2 hover:text-foreground hover:underline">
          {showAll ? "Kısalt" : `Tümü (${data.rates.length})`}
        </button>
      </div>
      {showAll && (
        <table className="mt-4 w-full text-sm">
          <thead>
            <tr className="kicker border-b border-ink text-left text-[10px] text-muted-foreground">
              <th className="py-1.5 font-semibold">Efektif</th>
              <th className="py-1.5 text-right font-semibold">Alış</th>
              <th className="py-1.5 text-right font-semibold">Satış</th>
            </tr>
          </thead>
          <tbody>
            {data.rates
              .filter((r) => r.banknoteBuying !== null)
              .map((r) => (
                <tr key={r.currencyCode} className="border-b border-rule">
                  <td className="py-1.5 font-mono text-xs">{r.currencyCode}</td>
                  <td className="py-1.5 text-right font-mono text-xs tabular">{fmt(r.banknoteBuying)}</td>
                  <td className="py-1.5 text-right font-mono text-xs tabular">{fmt(r.banknoteSelling)}</td>
                </tr>
              ))}
          </tbody>
        </table>
      )}
    </div>
  )
}
