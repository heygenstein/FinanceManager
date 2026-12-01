// Gazete bölümleri. "phase": henüz yapılmadıysa hangi fazda geleceği.
export interface NavItem {
  title: string
  href: string
  phase?: string
}

export const navItems: NavItem[] = [
  { title: "Ön Sayfa", href: "/" },
  { title: "Hesap Defteri", href: "/islemler" },
  { title: "Piyasalar", href: "#", phase: "Faz 1" },
  { title: "KAP ve Haberler", href: "#", phase: "Faz 2" },
  { title: "Halka Arz", href: "#", phase: "Faz 3" },
  { title: "Alarmlar", href: "#", phase: "Faz 4" },
]
