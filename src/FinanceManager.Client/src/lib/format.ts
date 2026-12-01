import { format, isToday, isYesterday, parseISO } from "date-fns"
import { tr } from "date-fns/locale"

// Tüm biçimlendirme tek yerde: arayüzün her yerinde aynı Türkçe biçimler kullanılsın.

const tryFormatter = new Intl.NumberFormat("tr-TR", { style: "currency", currency: "TRY", maximumFractionDigits: 2 })
const tryCompact = new Intl.NumberFormat("tr-TR", { style: "currency", currency: "TRY", notation: "compact", maximumFractionDigits: 1 })

export const formatTRY = (value: number) => tryFormatter.format(value)
export const formatTRYCompact = (value: number) => tryCompact.format(value)

// Ondalık sayısı "reference" büyüklüğüne göre seçilir (verilmezse değerin kendisi):
// fiyat değişimi gösterilirken fiyatın ölçeği kullanılır, böylece "+₺63,7500" yerine "+₺63,75" çıkar.
export function formatPrice(value: number, currency: string, reference: number = value) {
  const digits = Math.abs(reference) >= 10 ? 2 : 4
  const options: Intl.NumberFormatOptions = { minimumFractionDigits: digits, maximumFractionDigits: digits }
  if (currency === "TRY" || currency === "USD" || currency === "EUR")
    return new Intl.NumberFormat("tr-TR", { ...options, style: "currency", currency }).format(value)
  return new Intl.NumberFormat("tr-TR", options).format(value)
}

export const formatPercent = (value: number, withSign = true) =>
  `${withSign && value > 0 ? "+" : value < 0 ? "−" : ""}%${Math.abs(value).toLocaleString("tr-TR", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`

export const percentChange = (current: number, previous: number) =>
  previous === 0 ? null : ((current - previous) / previous) * 100

export const toIsoDate = (date: Date) => format(date, "yyyy-MM-dd")

export const formatShortDate = (iso: string) => format(parseISO(iso), "d MMM", { locale: tr })

export function formatDayHeading(iso: string) {
  const date = parseISO(iso)
  if (isToday(date)) return "Bugün"
  if (isYesterday(date)) return "Dün"
  return format(date, "d MMMM yyyy, EEEE", { locale: tr })
}

export const monthLabel = (year: number, month: number) =>
  format(new Date(year, month - 1, 1), "MMM", { locale: tr }).replace(".", "")

export const monthLongLabel = (year: number, month: number) =>
  format(new Date(year, month - 1, 1), "MMMM yyyy", { locale: tr })

export const formatTime = (iso: string) => format(parseISO(iso), "HH:mm")

export function greeting(now = new Date()) {
  const hour = now.getHours()
  if (hour < 6) return "İyi geceler"
  if (hour < 12) return "Günaydın"
  if (hour < 18) return "İyi günler"
  return "İyi akşamlar"
}
