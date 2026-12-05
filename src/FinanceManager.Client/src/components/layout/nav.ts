// Gazete bölümleri. "phase": henüz yapılmadıysa hangi fazda geleceği.
export interface NavItem {
  title: string
  href: string
  phase?: string
}

export const navItems: NavItem[] = [
  { title: "Gazete", href: "/gazete" },
  { title: "Ön Sayfa", href: "/" },
  { title: "Hesap Defteri", href: "/islemler" },
  { title: "Piyasalar", href: "/piyasalar" },
  { title: "KAP ve Haberler", href: "/haberler" },
  { title: "Halka Arz", href: "/halka-arz" },
  { title: "Alarmlar", href: "/alarmlar" },
  { title: "Bülten", href: "/bulten" },
]
