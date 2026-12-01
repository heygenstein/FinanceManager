import { Menu, Moon, Plus, Search, Sun } from "lucide-react"
import { useTheme } from "next-themes"
import { useEffect, useState } from "react"
import { Outlet } from "react-router"
import { CommandMenu } from "@/components/command-menu"
import { TickerTape } from "@/components/market/ticker-tape"
import { TransactionDialog } from "@/components/transactions/transaction-dialog"
import { Button } from "@/components/ui/button"
import { Kbd } from "@/components/ui/kbd"
import { Sheet, SheetContent, SheetTitle } from "@/components/ui/sheet"
import { Tooltip, TooltipContent, TooltipTrigger } from "@/components/ui/tooltip"
import { isBistOpen } from "@/lib/market"
import { useMarket } from "@/lib/queries"
import { cn } from "@/lib/utils"
import { useAppActions } from "./app-actions"
import { Logo, SidebarNav } from "./sidebar"

export function AppShell() {
  const { data: quotes } = useMarket()
  const [mobileNavOpen, setMobileNavOpen] = useState(false)

  return (
    <div className="relative min-h-svh">
      {/* Arka plan ışıması ve ızgara */}
      <div className="app-backdrop pointer-events-none fixed inset-x-0 top-0 -z-10 h-[640px]" />

      {/* Masaüstü kenar çubuğu */}
      <aside className="fixed inset-y-0 left-0 z-30 hidden w-64 flex-col border-r border-sidebar-border bg-sidebar/70 px-5 py-5 backdrop-blur-xl lg:flex">
        <Logo className="mb-8 px-1" />
        <SidebarNav />
        <div className="mt-auto rounded-xl border border-border/70 bg-muted/30 p-3 text-xs text-muted-foreground">
          <div className="mb-1 font-medium text-foreground">Kısayollar</div>
          <div className="flex items-center justify-between py-0.5">Komut paleti <Kbd>Ctrl K</Kbd></div>
          <div className="flex items-center justify-between py-0.5">Yeni gider <Kbd>N</Kbd></div>
          <div className="flex items-center justify-between py-0.5">Yeni gelir <Kbd>G</Kbd></div>
        </div>
      </aside>

      {/* Mobil menü */}
      <Sheet open={mobileNavOpen} onOpenChange={setMobileNavOpen}>
        <SheetContent side="left" className="w-72 p-5">
          <SheetTitle className="sr-only">Menü</SheetTitle>
          <Logo className="mb-8" />
          <SidebarNav onNavigate={() => setMobileNavOpen(false)} />
        </SheetContent>
      </Sheet>

      <div className="lg:pl-64">
        <header className="sticky top-0 z-20">
          <TickerTape quotes={quotes ?? []} />
          <TopBar onOpenMobileNav={() => setMobileNavOpen(true)} />
        </header>

        <main className="mx-auto w-full max-w-[1600px] px-4 pt-6 pb-16 sm:px-6 lg:px-8">
          <Outlet />
        </main>
      </div>

      <CommandMenu />
      <TransactionDialog />
    </div>
  )
}

function TopBar({ onOpenMobileNav }: { onOpenMobileNav: () => void }) {
  const { setCommandOpen, openNewTransaction } = useAppActions()
  const now = useNow()
  const bistOpen = isBistOpen(now)

  return (
    <div className="flex h-14 items-center gap-3 border-b border-border/60 bg-background/60 px-4 backdrop-blur-xl sm:px-6 lg:px-8">
      <Button variant="ghost" size="icon" className="lg:hidden" onClick={onOpenMobileNav} aria-label="Menüyü aç">
        <Menu />
      </Button>

      <button
        onClick={() => setCommandOpen(true)}
        className="flex h-9 w-full max-w-md items-center gap-2 rounded-lg border border-border bg-muted/40 px-3 text-sm text-muted-foreground transition-colors hover:bg-muted/70"
      >
        <Search className="size-4" />
        <span className="flex-1 text-left">Ara, git veya komut çalıştır…</span>
        <Kbd className="hidden sm:inline-flex">Ctrl K</Kbd>
      </button>

      <div className="ml-auto flex items-center gap-2">
        <Tooltip>
          <TooltipTrigger asChild>
            <div className="hidden items-center gap-2 rounded-full border border-border/70 px-3 py-1 text-xs text-muted-foreground md:flex">
              <span className="relative flex size-2">
                {bistOpen && <span className="absolute inline-flex size-full animate-ping rounded-full bg-positive opacity-60" />}
                <span className={cn("relative inline-flex size-2 rounded-full", bistOpen ? "bg-positive" : "bg-muted-foreground/50")} />
              </span>
              BIST {bistOpen ? "açık" : "kapalı"}
              <span className="font-mono tabular text-foreground/80">
                {now.toLocaleTimeString("tr-TR", { hour: "2-digit", minute: "2-digit" })}
              </span>
            </div>
          </TooltipTrigger>
          <TooltipContent>Pay piyasası seansı: hafta içi 10:00 – 18:10</TooltipContent>
        </Tooltip>

        <ThemeToggle />

        <Button onClick={() => openNewTransaction()} className="gap-1.5 shadow-[0_0_20px_-6px_var(--brand)]">
          <Plus className="size-4" />
          <span className="hidden sm:inline">Yeni işlem</span>
        </Button>
      </div>
    </div>
  )
}

function ThemeToggle() {
  const { resolvedTheme, setTheme } = useTheme()
  const dark = resolvedTheme === "dark"
  return (
    <Button variant="ghost" size="icon" onClick={() => setTheme(dark ? "light" : "dark")} aria-label="Temayı değiştir">
      {dark ? <Sun /> : <Moon />}
    </Button>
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
