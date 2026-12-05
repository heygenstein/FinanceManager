import { format } from "date-fns"
import { tr } from "date-fns/locale"
import { Menu, Moon, Plus, Search, Sun } from "lucide-react"
import { useTheme } from "next-themes"
import { useEffect, useRef, useState } from "react"
import { toast } from "sonner"
import { NavLink, Outlet } from "react-router"
import { CommandMenu } from "@/components/command-menu"
import { TickerTape } from "@/components/market/ticker-tape"
import { TransactionDialog } from "@/components/transactions/transaction-dialog"
import { Button } from "@/components/ui/button"
import { Kbd } from "@/components/ui/kbd"
import { Sheet, SheetContent, SheetTitle } from "@/components/ui/sheet"
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip"
import { issueNumber } from "@/lib/headline"
import { isBistOpen } from "@/lib/market"
import { useDataSources, useMarket, useNotifications, useUnreadCount } from "@/lib/queries"
import { cn } from "@/lib/utils"
import { useAppActions } from "./app-actions"
import { navItems } from "./nav"

export function AppShell() {
  const { data: quotes } = useMarket()

  return (
    <div className="min-h-svh">
      <div className="mx-auto w-full max-w-[1320px] px-4 sm:px-8">
        <Masthead />
        <SectionNav />
      </div>

      <div className="sticky top-0 z-20 bg-background/95 backdrop-blur-sm">
        <div className="mx-auto max-w-[1320px] px-4 sm:px-8">
          <TickerTape quotes={quotes ?? []} />
        </div>
      </div>

      <main className="mx-auto w-full max-w-[1320px] px-4 pt-8 pb-10 sm:px-8">
        <Outlet />
      </main>

      <Colophon />
      <CommandMenu />
      <TransactionDialog />
    </div>
  )
}

// Gazete künyesi: sayı numarası, ad, tarih, saat ve borsa durumu.
function Masthead() {
  const now = useNow()
  const bistOpen = isBistOpen(now)

  return (
    <header className="pt-5">
      <div className="kicker flex items-center justify-between gap-4 pb-2 text-muted-foreground">
        <span>Sayı {issueNumber(now)} · Kişisel baskı</span>
        <span className="hidden sm:inline">Teknoloji, ekonomi ve spor; her sabah</span>
        <ThemeToggle />
      </div>

      <div className="rule-double grid grid-cols-[1fr_auto_1fr] items-end gap-4 pt-4 pb-3">
        <div className="hidden text-sm leading-snug text-muted-foreground md:block">
          <div className="font-medium text-foreground">{format(now, "EEEE", { locale: tr })}</div>
          {format(now, "d MMMM yyyy", { locale: tr })}
        </div>

        <div className="col-span-3 text-center md:col-span-1">
          <h1 className="headline text-[2.6rem] leading-none sm:text-6xl" style={{ fontVariationSettings: '"opsz" 144, "SOFT" 0, "WONK" 1' }}>
            Sabah Bülteni
          </h1>
        </div>

        <div className="hidden text-right text-sm leading-snug text-muted-foreground md:block">
          <Tooltip>
            <TooltipTrigger asChild>
              <div className="inline-flex items-center gap-1.5 font-medium text-foreground">
                <span className={cn("inline-block size-1.5 rounded-full", bistOpen ? "animate-pulse bg-positive" : "bg-muted-foreground/60")} />
                BIST {bistOpen ? "seansta" : "kapalı"}
              </div>
            </TooltipTrigger>
            <TooltipContent>Pay piyasası seansı: hafta içi 10:00 – 18:10</TooltipContent>
          </Tooltip>
          <div className="font-mono tabular">İstanbul {format(now, "HH:mm")}</div>
          <FreshnessNote />
          <UnreadNote />
        </div>
      </div>
    </header>
  )
}

// Gazete bölümleri gibi yatay menü + arama + yeni kayıt.
function SectionNav() {
  const { setCommandOpen, openNewTransaction } = useAppActions()
  const [mobileOpen, setMobileOpen] = useState(false)

  const links = (onNavigate?: () => void) =>
    navItems.map((item) =>
      item.phase ? (
        <Tooltip key={item.title}>
          <TooltipTrigger asChild>
            <span className="cursor-not-allowed py-2.5 text-muted-foreground/55">{item.title}</span>
          </TooltipTrigger>
          <TooltipContent>{item.phase} ile gelecek</TooltipContent>
        </Tooltip>
      ) : (
        <NavLink
          key={item.title}
          to={item.href}
          end
          onClick={onNavigate}
          className={({ isActive }) =>
            cn(
              "relative py-2.5 transition-colors hover:text-foreground",
              isActive ? "text-foreground after:absolute after:inset-x-0 after:-bottom-px after:h-[3px] after:bg-ink" : "text-muted-foreground",
            )
          }
        >
          {item.title}
        </NavLink>
      ),
    )

  return (
    <nav className="rule-b flex items-center gap-6 border-t border-ink text-sm font-medium">
      <Button variant="ghost" size="icon-sm" className="md:hidden" onClick={() => setMobileOpen(true)} aria-label="Bölümler">
        <Menu />
      </Button>
      <div className="hidden items-center gap-6 md:flex">{links()}</div>

      <div className="ml-auto flex items-center gap-2 py-1.5">
        <button
          onClick={() => setCommandOpen(true)}
          className="flex h-8 items-center gap-2 border-b border-transparent px-1 text-sm text-muted-foreground transition-colors hover:border-ink hover:text-foreground"
        >
          <Search className="size-3.5" />
          <span className="hidden sm:inline">Ara</span>
          <Kbd className="hidden sm:inline-flex">Ctrl K</Kbd>
        </button>
        <Button size="sm" onClick={() => openNewTransaction()} className="gap-1.5">
          <Plus className="size-3.5" />
          Kayıt ekle
        </Button>
      </div>

      <Sheet open={mobileOpen} onOpenChange={setMobileOpen}>
        <SheetContent side="left" className="w-72 p-6">
          <SheetTitle className="headline mb-6 text-2xl">Bölümler</SheetTitle>
          <div className="flex flex-col gap-1 text-base">{links(() => setMobileOpen(false))}</div>
        </SheetContent>
      </Sheet>
    </nav>
  )
}

// Sayfa sonu künyesi: kaynaklar ve kısayollar.
function Colophon() {
  return (
    <footer className="mx-auto max-w-[1320px] px-4 pb-10 sm:px-8">
      <div className="rule-thick flex flex-wrap items-start justify-between gap-6 pt-4 text-xs text-muted-foreground">
        <div className="max-w-xl leading-relaxed">
          <span className="kicker text-foreground">Künye · </span>
          Piyasa verileri Yahoo Finance'ten alınır; borsa ve emtia fiyatları yaklaşık 15 dakika gecikmelidir. Gram altın, ons altın ve
          dolar kurundan hesaplanır. Bu bülten yatırım tavsiyesi değildir.
        </div>
        <div className="flex flex-wrap gap-x-4 gap-y-1">
          <span><Kbd>Ctrl K</Kbd> komutlar</span>
          <span><Kbd>N</Kbd> yeni gider</span>
          <span><Kbd>G</Kbd> yeni gelir</span>
        </div>
      </div>
    </footer>
  )
}

// Okunmamış bildirim varsa künyede göster. Uygulama açıkken yeni bildirim gelirse köşede kısa bir uyarı çıkar.
function UnreadNote() {
  const { data } = useUnreadCount()
  const { data: notifications } = useNotifications()
  const seen = useRef<Set<number> | null>(null)

  useEffect(() => {
    if (!notifications) return
    if (seen.current === null) {
      seen.current = new Set(notifications.map((n) => n.id))   // ilk yükleme: eskiler için uyarı yok
      return
    }
    for (const n of notifications) {
      if (seen.current.has(n.id)) continue
      seen.current.add(n.id)
      if (!n.isRead) toast(n.title, { description: n.kind === "MorningSummary" ? "Sabah özeti hazır" : n.body })
    }
  }, [notifications])

  if (!data?.count) return null
  return (
    <NavLink to="/alarmlar" className="text-xs font-medium text-brand italic underline-offset-2 hover:underline">
      {data.count} yeni bildirim
    </NavLink>
  )
}

// Bir veri kaynağı bayatsa künyede uyarı göster; tıklayınca kaynak durumuna gider.
function FreshnessNote() {
  const { data } = useDataSources()
  const stale = data?.filter((s) => s.isStale) ?? []
  if (!data) return null
  return stale.length === 0 ? (
    <div className="text-xs italic">veriler güncel</div>
  ) : (
    <NavLink to="/piyasalar#kaynaklar" className="text-xs text-negative italic underline-offset-2 hover:underline">
      bayat veri: {stale.map((s) => s.title).join(", ")}
    </NavLink>
  )
}

function ThemeToggle() {
  const { resolvedTheme, setTheme } = useTheme()
  const dark = resolvedTheme === "dark"
  return (
    <button
      onClick={() => setTheme(dark ? "light" : "dark")}
      className="kicker inline-flex items-center gap-1.5 text-muted-foreground transition-colors hover:text-foreground"
      aria-label="Baskıyı değiştir"
    >
      {dark ? <Sun className="size-3" /> : <Moon className="size-3" />}
      {dark ? "Gündüz baskısı" : "Gece baskısı"}
    </button>
  )
}

function useNow(intervalMs = 15_000) {
  const [now, setNow] = useState(() => new Date())
  useEffect(() => {
    const id = setInterval(() => setNow(new Date()), intervalMs)
    return () => clearInterval(id)
  }, [intervalMs])
  return now
}
