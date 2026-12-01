import { Bell, Building2, CandlestickChart, LayoutDashboard, Newspaper, ReceiptText, type LucideIcon } from "lucide-react"

export interface NavItem {
  title: string
  href: string
  icon: LucideIcon
  phase?: string // henüz yapılmadıysa hangi fazda geleceği
}

export const navSections: { title: string; items: NavItem[] }[] = [
  {
    title: "Genel",
    items: [{ title: "Sabah Paneli", href: "/", icon: LayoutDashboard }],
  },
  {
    title: "Kişisel Finans",
    items: [{ title: "Gelir ve Giderler", href: "/islemler", icon: ReceiptText }],
  },
  {
    title: "Piyasalar",
    items: [
      { title: "Piyasa Takibi", href: "#", icon: CandlestickChart, phase: "Faz 1" },
      { title: "KAP ve Haberler", href: "#", icon: Newspaper, phase: "Faz 2" },
      { title: "Halka Arz", href: "#", icon: Building2, phase: "Faz 3" },
      { title: "Bildirimler", href: "#", icon: Bell, phase: "Faz 4" },
    ],
  },
]
