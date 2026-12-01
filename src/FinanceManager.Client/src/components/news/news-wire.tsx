import { format, isToday, parseISO } from "date-fns"
import { tr } from "date-fns/locale"
import { useWatchlist } from "@/lib/queries"
import type { NewsView, WatchlistEntry } from "@/lib/types"

// Haber bandı: saat, kaynak, başlık. Haberin metni değil, sadece başlığı ve kaynağa giden bağlantı.
// Başlıkta takip listesindeki bir şirket geçiyorsa yanında küçük bir "takipte" işareti çıkar.
export function NewsWire({ items }: { items: NewsView[] }) {
  const { data: watchlist } = useWatchlist()
  const matchers = buildMatchers(watchlist ?? [])

  if (items.length === 0) return <p className="deck py-6 text-center text-muted-foreground">Henüz haber yok.</p>

  return (
    <ul className="divide-y divide-rule">
      {items.map((n) => {
        const related = matchers.filter((m) => m.pattern.test(n.title)).map((m) => m.code)
        const date = parseISO(n.publishedAt)
        return (
          <li key={n.id}>
            <a href={n.url} target="_blank" rel="noreferrer" className="group block py-2.5">
              <div className="kicker flex items-baseline gap-2 text-[10px] text-muted-foreground">
                <time className="font-mono tabular">{isToday(date) ? format(date, "HH:mm") : format(date, "d MMM HH:mm", { locale: tr })}</time>
                <span>{n.source}</span>
                {related.length > 0 && <span className="text-brand">takipte: {related.join(", ")}</span>}
              </div>
              <div className="headline mt-0.5 text-[15px] leading-snug font-medium text-pretty group-hover:underline group-hover:decoration-1 group-hover:underline-offset-2">
                {n.title}
              </div>
            </a>
          </li>
        )
      })}
    </ul>
  )
}

// "ASELS.IS / ASELSAN Elektronik" -> başlıkta "ASELS" ya da "ASELSAN" geçerse eşleş.
// Hisse kodu ve adın ilk kelimesi (en az 4 harf) TAM KELİME olarak aranır; büyük/küçük harf duyarsız.
// Kelimenin iki yanında harf olmamalı: "ASELSAN'dan" eşleşir, "Türkiye" ("Türk Hava Yolları"nın "Türk"ü) eşleşmez.
function buildMatchers(watchlist: WatchlistEntry[]) {
  const escape = (s: string) => s.replace(/[.*+?^${}()|[\]\\]/g, "\\$&")
  return watchlist
    .filter((w) => w.symbol.endsWith(".IS"))
    .map((w) => {
      const code = w.symbol.replace(".IS", "")
      const firstWord = w.name.split(" ")[0]
      const words = [code, ...(firstWord.length >= 4 ? [firstWord] : [])]
      return { code, pattern: new RegExp(`(^|[^\\p{L}])(${words.map(escape).join("|")})(?=$|[^\\p{L}])`, "iu") }
    })
}
