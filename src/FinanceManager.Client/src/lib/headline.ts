import { differenceInCalendarDays, startOfYear } from "date-fns"
import { formatTRY, percentChange } from "./format"
import type { MarketQuote, Overview } from "./types"

// Gazetenin "sayı" numarası: yılın kaçıncı günü.
export const issueNumber = (date = new Date()) => differenceInCalendarDays(date, startOfYear(date)) + 1

const pct = (value: number) => `%${Math.abs(value).toLocaleString("tr-TR", { minimumFractionDigits: 1, maximumFractionDigits: 1 })}`

// Günün manşeti: yalnızca gerçek veriden, kalıp cümlelerle üretilir (yapay zekâ değil, uydurma yok).
// Örn. "Borsa yükselişte; Brent petrol %4,5 değer kazandı"
export function buildHeadline(quotes: MarketQuote[] | undefined): string {
  if (!quotes || quotes.length === 0) return "Piyasa verileri bekleniyor"

  const bist = quotes.find((q) => q.symbol === "XU100.IS")
  let first = "Piyasalarda karışık bir gün"
  if (bist) {
    const c = bist.changePercent
    if (c >= 1.5) first = `Borsa güçlü yükselişte: BIST 100 ${pct(c)} yukarıda`
    else if (c >= 0.3) first = "Borsa yükselişte"
    else if (c <= -1.5) first = `Borsada sert satış: BIST 100 ${pct(c)} aşağıda`
    else if (c <= -0.3) first = "Borsa satış baskısı altında"
    else first = "Borsa yatay seyrediyor"
  }

  // İkinci cümle: borsa dışındaki en büyük hareket.
  const mover = quotes
    .filter((q) => q.symbol !== "XU100.IS")
    .sort((a, b) => Math.abs(b.changePercent) - Math.abs(a.changePercent))[0]

  if (!mover || Math.abs(mover.changePercent) < 0.3) return first
  const verb = mover.changePercent > 0 ? "değer kazandı" : "değer kaybetti"
  return `${first}; ${inSentence(mover.name)} ${pct(mover.changePercent)} ${verb}`
}

// "Brent Petrol" -> "Brent petrol", "Gram Altın" -> "gram altın": cümle içinde doğal dursun.
function inSentence(name: string) {
  const lowerable = ["Gram", "Ons", "Dolar", "Euro"]
  const [firstWord, ...rest] = name.split(" ")
  const head = lowerable.includes(firstWord) ? firstWord.toLocaleLowerCase("tr-TR") : firstWord
  return [head, ...rest.map((w) => w.toLocaleLowerCase("tr-TR"))].join(" ")
}

// Manşet haberinin gövde paragrafı: rakamları düz cümleyle anlatır.
export function buildMarketParagraph(quotes: MarketQuote[] | undefined, bistOpen: boolean): string | null {
  if (!quotes || quotes.length === 0) return null
  const find = (symbol: string) => quotes.find((q) => q.symbol === symbol)
  const num = (v: number, digits = 2) => v.toLocaleString("tr-TR", { minimumFractionDigits: digits, maximumFractionDigits: digits })
  // "%1,8 artışla" / "%1,0 düşüşle"
  const move = (q: MarketQuote) => `${pct(q.changePercent)} ${q.changePercent >= 0 ? "artışla" : "düşüşle"}`

  const parts: string[] = []
  const bist = find("XU100.IS")
  if (bist)
    parts.push(
      bistOpen
        ? `BIST 100 seansta ${move(bist)} ${num(bist.price)} puandan işlem görüyor.`
        : `BIST 100 son seansı ${move(bist)} ${num(bist.price)} puandan kapattı.`,
    )
  const usd = find("USDTRY=X")
  const eur = find("EURTRY=X")
  if (usd && eur) parts.push(`Dolar ${num(usd.price, 4)} TL, euro ${num(eur.price, 4)} TL seviyesinde.`)
  const gram = find("GRAM-ALTIN")
  const ons = find("GC=F")
  if (gram && ons) parts.push(`Gram altın ${move(gram)} ${num(gram.price)} TL'de; ons ${num(ons.price)} dolar.`)
  const btc = find("BTC-USD")
  if (btc) parts.push(`Kripto tarafında Bitcoin ${move(btc)} ${num(btc.price, 0)} dolardan işlem görüyor.`)
  return parts.join(" ")
}

// Manşetin altındaki "spot" cümlesi: kişisel durum özeti.
export function buildDeck(overview: Overview | undefined, today: number): string | null {
  if (!overview?.hasTransactions) return null
  const spent = overview.currentMonth.expense
  const previous = overview.spendingCurve.find((p) => p.day === today)?.previous ?? null
  const change = previous ? percentChange(spent, previous) : null

  let text = `Bu ay şimdiye kadar ${formatTRY(spent)} harcadın`
  if (change !== null && Math.abs(change) >= 1)
    text += `, geçen ayın aynı dönemine göre ${pct(change)} ${change < 0 ? "daha az" : "daha fazla"}`
  text += "."
  const top = overview.expenseByCategory[0]
  if (top && spent > 0) text += ` En büyük kalem ${top.categoryName.toLocaleLowerCase("tr-TR")}: ${formatTRY(top.total)}.`
  return text
}
