import { BellRing, CandlestickChart, Mail, Database, Landmark, LayoutDashboard, Moon, Newspaper, ReceiptText, Sun, Trash2, TrendingDown, TrendingUp } from "lucide-react"
import { useTheme } from "next-themes"
import { useNavigate } from "react-router"
import { useAppActions } from "@/components/layout/app-actions"
import {
  Command,
  CommandDialog,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
  CommandSeparator,
  CommandShortcut,
} from "@/components/ui/command"
import { formatPercent, formatPrice } from "@/lib/format"
import { useMarket, useOverview, useSampleData } from "@/lib/queries"
import { cn } from "@/lib/utils"

// Ctrl+K: klavyeden her yere ulaşmak için komut paleti (cmdk).
export function CommandMenu() {
  const { commandOpen, setCommandOpen, openNewTransaction } = useAppActions()
  const navigate = useNavigate()
  const { setTheme } = useTheme()
  const { data: quotes } = useMarket()
  const { data: overview } = useOverview()
  const sample = useSampleData()

  const run = (action: () => void) => {
    setCommandOpen(false)
    action()
  }

  return (
    <CommandDialog open={commandOpen} onOpenChange={setCommandOpen} title="Komut paleti" description="Sayfa, işlem veya piyasa ara">
      {/* shadcn'in bu sürümünde CommandDialog içeriği <Command> ile sarmıyor; sarmazsak cmdk çöker. */}
      <Command>
      <CommandInput placeholder="Ara veya komut yaz…" />
      <CommandList>
        <CommandEmpty>Sonuç bulunamadı.</CommandEmpty>

        <CommandGroup heading="Hızlı işlemler">
          <CommandItem onSelect={() => openNewTransaction("Expense")}>
            <TrendingDown className="text-negative" /> Yeni gider ekle <CommandShortcut>N</CommandShortcut>
          </CommandItem>
          <CommandItem onSelect={() => openNewTransaction("Income")}>
            <TrendingUp className="text-positive" /> Yeni gelir ekle <CommandShortcut>G</CommandShortcut>
          </CommandItem>
        </CommandGroup>

        <CommandGroup heading="Sayfalar">
          <CommandItem onSelect={() => run(() => navigate("/"))}>
            <Newspaper /> Gazete: günün sabah gazetesi
          </CommandItem>
          <CommandItem onSelect={() => run(() => navigate("/panel"))}>
            <LayoutDashboard /> Panel: piyasalar ve hesap özeti
          </CommandItem>
          <CommandItem onSelect={() => run(() => navigate("/islemler"))}>
            <ReceiptText /> Hesap defteri
          </CommandItem>
          <CommandItem onSelect={() => run(() => navigate("/piyasalar"))}>
            <CandlestickChart /> Piyasalar ve takip listesi
          </CommandItem>
          <CommandItem onSelect={() => run(() => navigate("/haberler"))}>
            <Newspaper /> KAP ve haberler
          </CommandItem>
          <CommandItem onSelect={() => run(() => navigate("/halka-arz"))}>
            <Landmark /> Halka arz masası
          </CommandItem>
          <CommandItem onSelect={() => run(() => navigate("/alarmlar"))}>
            <BellRing /> Alarmlar ve bildirimler
          </CommandItem>
          <CommandItem onSelect={() => run(() => navigate("/bulten"))}>
            <Mail /> Bülten: arkadaş baskısı
          </CommandItem>
        </CommandGroup>

        {quotes && quotes.length > 0 && (
          <CommandGroup heading="Piyasalar">
            {quotes.map((q) => (
              <CommandItem key={q.symbol} value={`${q.name} ${q.symbol}`} onSelect={() => run(() => navigate("/piyasalar"))}>
                <span className="flex-1">{q.name}</span>
                <span className="font-mono text-xs tabular text-muted-foreground">
                  {formatPrice(q.price, q.assetClass === "Index" ? "" : q.currency)}
                </span>
                <span className={cn("w-16 text-right font-mono text-xs tabular", q.changePercent >= 0 ? "text-positive" : "text-negative")}>
                  {formatPercent(q.changePercent)}
                </span>
              </CommandItem>
            ))}
          </CommandGroup>
        )}

        <CommandSeparator />
        <CommandGroup heading="Ayarlar">
          <CommandItem onSelect={() => run(() => setTheme("dark"))}>
            <Moon /> Koyu tema
          </CommandItem>
          <CommandItem onSelect={() => run(() => setTheme("light"))}>
            <Sun /> Açık tema
          </CommandItem>
          {overview?.hasSampleData ? (
            <CommandItem onSelect={() => run(() => sample.clear.mutate())}>
              <Trash2 /> Örnek verileri temizle
            </CommandItem>
          ) : (
            <CommandItem onSelect={() => run(() => sample.load.mutate())}>
              <Database /> Örnek verileri yükle
            </CommandItem>
          )}
        </CommandGroup>
      </CommandList>
      </Command>
    </CommandDialog>
  )
}
