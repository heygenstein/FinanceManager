import {
  BriefcaseBusiness,
  Bus,
  Coins,
  House,
  Receipt,
  Shapes,
  ShoppingBasket,
  type LucideIcon,
} from "lucide-react"

// Kategori -> ikon ve renk eşlemesi. Bilinmeyen (ileride eklenecek) kategoriler varsayılanı alır.
interface CategoryStyle {
  icon: LucideIcon
  color: string // CSS rengi (tema değişkeni)
}

const styles: Record<string, CategoryStyle> = {
  Maaş: { icon: BriefcaseBusiness, color: "var(--chart-2)" },
  "Diğer Gelir": { icon: Coins, color: "var(--chart-4)" },
  Kira: { icon: House, color: "var(--chart-1)" },
  Market: { icon: ShoppingBasket, color: "var(--chart-2)" },
  Fatura: { icon: Receipt, color: "var(--chart-3)" },
  Ulaşım: { icon: Bus, color: "var(--chart-4)" },
  "Diğer Gider": { icon: Shapes, color: "var(--chart-6)" },
}

const fallback: CategoryStyle = { icon: Shapes, color: "var(--chart-7)" }

export const categoryStyle = (name: string): CategoryStyle => styles[name] ?? fallback
