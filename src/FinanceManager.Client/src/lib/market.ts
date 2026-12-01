import type { Format } from "@number-flow/react"
import type { MarketQuote } from "./types"

// Göstergenin fiyatı hangi biçimde gösterilsin? Endeks puanında para birimi simgesi olmaz.
export function priceFormat(quote: MarketQuote): Format {
  const digits = quote.price >= 1000 ? 2 : quote.price >= 10 ? 2 : 4
  const base: Format = { minimumFractionDigits: digits, maximumFractionDigits: digits }
  if (quote.assetClass === "Index") return base
  if (["TRY", "USD", "EUR"].includes(quote.currency)) return { ...base, style: "currency", currency: quote.currency }
  return base
}

// Panelde öne çıkan dört gösterge; diğerleri kompakt listede.
export const FEATURED_SYMBOLS = ["XU100.IS", "USDTRY=X", "GRAM-ALTIN", "BTC-USD"]

// Borsa İstanbul pay piyasası seans saatleri (hafta içi 10:00–18:10, İstanbul saati).
export function isBistOpen(now = new Date()) {
  const parts = new Intl.DateTimeFormat("en-GB", {
    timeZone: "Europe/Istanbul",
    weekday: "short",
    hour: "2-digit",
    minute: "2-digit",
    hour12: false,
  }).formatToParts(now)
  const get = (type: string) => parts.find((p) => p.type === type)?.value ?? ""
  const weekday = get("weekday")
  const minutes = Number(get("hour")) * 60 + Number(get("minute"))
  return !["Sat", "Sun"].includes(weekday) && minutes >= 10 * 60 && minutes < 18 * 60 + 10
}
