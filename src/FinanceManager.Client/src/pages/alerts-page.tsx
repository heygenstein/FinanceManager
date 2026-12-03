import { formatDistanceToNowStrict, parseISO } from "date-fns"
import { tr } from "date-fns/locale"
import { ArrowUpRight, Loader2, Send, X } from "lucide-react"
import { useState } from "react"
import { toast } from "sonner"
import { SectionHeader } from "@/components/dashboard/section-header"
import { Button } from "@/components/ui/button"
import { Skeleton } from "@/components/ui/skeleton"
import { formatPrice } from "@/lib/format"
import { useAlertActions, useAlertRules, useChannels, useCreateAlert, useNotifications, useWatchlist } from "@/lib/queries"
import type { AlertType, NotificationView } from "@/lib/types"
import { cn } from "@/lib/utils"

const ago = (iso: string) => formatDistanceToNowStrict(parseISO(iso), { locale: tr, addSuffix: true })

const types: { value: AlertType; label: string; price: boolean; hint: string }[] = [
  { value: "PriceAbove", label: "Fiyat üstü", price: true, hint: "Fiyat bu seviyeye ya da üstüne çıkınca" },
  { value: "PriceBelow", label: "Fiyat altı", price: true, hint: "Fiyat bu seviyeye ya da altına inince" },
  { value: "DailyMoveAbove", label: "Günlük hareket", price: true, hint: "Gün içinde ± bu yüzdeden fazla oynayınca" },
  { value: "WatchlistDisclosure", label: "KAP", price: false, hint: "Takip listendeki bir şirket KAP'a bildirim yapınca" },
  { value: "IpoApproved", label: "Halka arz onayı", price: false, hint: "SPK bülteninde yeni onay çıkınca" },
  { value: "IpoApplication", label: "Halka arz başvurusu", price: false, hint: "SPK listesine yeni başvuru eklenince" },
]

export function AlertsPage() {
  return (
    <div className="space-y-10">
      <header>
        <div className="kicker text-brand">Alarmlar</div>
        <h1 className="headline mt-2 text-5xl">Alarm masası</h1>
        <p className="deck mt-2 max-w-2xl text-lg text-muted-foreground">
          Kuralını yaz, gerisini bülten izlesin: fiyat seviyeleri, KAP bildirimleri, halka arzlar ve her sabah 08:30'da özet.
        </p>
      </header>

      <div className="grid gap-12 lg:grid-cols-12 lg:gap-0 lg:divide-x lg:divide-rule">
        <div className="space-y-10 lg:col-span-7 lg:pr-10">
          <NewRule />
          <RuleList />
        </div>
        <aside className="space-y-10 lg:col-span-5 lg:pl-8">
          <Inbox />
          <TelegramBox />
        </aside>
      </div>
    </div>
  )
}

function NewRule() {
  const { data: watchlist } = useWatchlist()
  const create = useCreateAlert()
  const [type, setType] = useState<AlertType>("PriceBelow")
  const [symbol, setSymbol] = useState("")
  const [threshold, setThreshold] = useState("")
  const meta = types.find((t) => t.value === type)!
  const selected = watchlist?.find((w) => w.symbol === symbol)

  const submit = () => {
    const value = Number(threshold.replace(/\./g, "").replace(",", "."))
    create.mutate(
      { type, symbol: meta.price ? symbol : null, threshold: meta.price ? value : null },
      {
        onSuccess: () => {
          toast.success("Alarm kuruldu")
          setThreshold("")
        },
        onError: (e) => toast.error(e.message),
      },
    )
  }

  return (
    <section>
      <SectionHeader kicker="Yeni kural" title="Alarm kur" />
      <div className="mb-4 flex flex-wrap gap-x-5 gap-y-2 border-b border-rule pb-3 text-sm">
        {types.map((t) => (
          <button
            key={t.value}
            onClick={() => setType(t.value)}
            className={cn("border-b-2 pb-0.5", type === t.value ? "border-ink font-medium" : "border-transparent text-muted-foreground hover:text-foreground")}
          >
            {t.label}
          </button>
        ))}
      </div>
      <p className="mb-4 text-sm text-muted-foreground italic">{meta.hint}.</p>

      <div className="flex flex-wrap items-end gap-4">
        {meta.price && (
          <>
            <label className="flex min-w-48 flex-col gap-1 text-xs text-muted-foreground">
              <span className="kicker">Menkul</span>
              <select
                value={symbol}
                onChange={(e) => setSymbol(e.target.value)}
                className="border-b border-ink/40 bg-transparent pb-1 text-sm text-foreground outline-none focus:border-ink"
              >
                <option value="">Takip listesinden seç…</option>
                {watchlist?.map((w) => (
                  <option key={w.symbol} value={w.symbol}>
                    {w.name} ({w.symbol})
                  </option>
                ))}
              </select>
            </label>
            <label className="flex w-40 flex-col gap-1 text-xs text-muted-foreground">
              <span className="kicker">{type === "DailyMoveAbove" ? "Eşik (%)" : "Fiyat seviyesi"}</span>
              <input
                value={threshold}
                onChange={(e) => setThreshold(e.target.value)}
                inputMode="decimal"
                placeholder={type === "DailyMoveAbove" ? "3" : "0,00"}
                className="border-b border-ink/40 bg-transparent pb-1 font-mono text-sm text-foreground outline-none focus:border-ink"
              />
            </label>
            {selected?.quote && (
              <span className="pb-1.5 text-xs text-muted-foreground italic">
                şu an {formatPrice(selected.quote.price, selected.currency)}
              </span>
            )}
          </>
        )}
        <Button onClick={submit} disabled={create.isPending || (meta.price && (!symbol || !threshold))}>
          {create.isPending && <Loader2 className="size-4 animate-spin" />}
          Alarmı kur
        </Button>
      </div>
      {meta.price && !watchlist?.length && (
        <p className="mt-3 text-xs text-muted-foreground italic">Fiyat alarmı için önce Piyasalar sayfasından takip listene menkul ekle.</p>
      )}
    </section>
  )
}

function RuleList() {
  const { data: rules, isLoading } = useAlertRules()
  const actions = useAlertActions()

  return (
    <section>
      <SectionHeader
        kicker="Kurallarım"
        title="Kurulu alarmlar"
        action={
          <Button variant="ghost" size="sm" onClick={() => actions.evaluate.mutate()} disabled={actions.evaluate.isPending} className="text-muted-foreground">
            {actions.evaluate.isPending && <Loader2 className="size-3.5 animate-spin" />}
            Şimdi kontrol et
          </Button>
        }
      />
      {isLoading ? (
        <Skeleton className="h-40" />
      ) : !rules?.length ? (
        <p className="deck text-muted-foreground">Henüz alarm yok. Yukarıdan ilkini kur; kurallar 5 dakikada bir kontrol edilir.</p>
      ) : (
        <ul className="divide-y divide-rule">
          {rules.map((r) => (
            <li key={r.id} className={cn("group flex items-baseline gap-3 py-2.5", !r.isActive && "opacity-50")}>
              <div className="min-w-0 flex-1">
                <div className="headline text-[17px] font-medium">{r.description}</div>
                <div className="text-xs text-muted-foreground">
                  {r.lastTriggeredAt ? `Son çalma ${ago(r.lastTriggeredAt)}` : "Henüz çalmadı"} · kuruldu {ago(r.createdAt)}
                </div>
              </div>
              <button
                onClick={() => actions.toggle.mutate({ id: r.id, isActive: !r.isActive })}
                className="kicker text-[10px] text-muted-foreground underline-offset-2 hover:text-foreground hover:underline"
              >
                {r.isActive ? "Duraklat" : "Etkinleştir"}
              </button>
              <button aria-label="Sil" onClick={() => actions.remove.mutate(r.id)} className="text-muted-foreground opacity-0 group-hover:opacity-100 hover:text-negative focus-visible:opacity-100">
                <X className="size-3.5" />
              </button>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

function Inbox() {
  const { data: items, isLoading } = useNotifications()
  const actions = useAlertActions()
  const unread = items?.filter((n) => !n.isRead).length ?? 0

  return (
    <section>
      <SectionHeader
        kicker="Bildirim kutusu"
        title={unread > 0 ? `${unread} okunmamış` : "Bildirimler"}
        action={
          unread > 0 ? (
            <button onClick={() => actions.readAll.mutate()} className="text-xs text-muted-foreground underline-offset-2 hover:text-foreground hover:underline">
              Tümünü okundu say
            </button>
          ) : undefined
        }
      />
      <div className="mb-3 flex gap-3">
        <Button variant="outline" size="sm" onClick={() => actions.summary.mutate()} disabled={actions.summary.isPending}>
          Sabah özetini şimdi hazırla
        </Button>
      </div>
      {isLoading ? (
        <Skeleton className="h-64" />
      ) : !items?.length ? (
        <p className="deck text-muted-foreground">Bildirim yok. Alarmlar çaldıkça ve her sabah özet burada birikir.</p>
      ) : (
        <ul className="divide-y divide-rule">{items.map((n) => <NotificationItem key={n.id} n={n} />)}</ul>
      )}
    </section>
  )
}

function NotificationItem({ n }: { n: NotificationView }) {
  const [open, setOpen] = useState(false)
  const summary = n.kind === "MorningSummary"
  return (
    <li className={cn("py-3", !n.isRead && "shadow-[inset_3px_0_0_0_var(--brand)] pl-3")}>
      <div className="kicker flex items-baseline gap-2 text-[10px] text-muted-foreground">
        {summary ? "Sabah özeti" : "Alarm"} · {ago(n.createdAt)}
        {n.sentToTelegram && <span className="inline-flex items-center gap-0.5"><Send className="size-2.5" /> telegram</span>}
      </div>
      <div className="headline mt-0.5 text-[15px] leading-snug font-medium">{n.title}</div>
      {summary ? (
        <>
          {open && <pre className="mt-2 font-sans text-sm leading-relaxed whitespace-pre-wrap text-muted-foreground">{n.body}</pre>}
          <button onClick={() => setOpen((v) => !v)} className="mt-1 text-xs text-muted-foreground underline-offset-2 hover:text-foreground hover:underline">
            {open ? "Kısalt" : "Özeti oku"}
          </button>
        </>
      ) : (
        <p className="mt-0.5 text-sm text-muted-foreground">{n.body}</p>
      )}
      {n.url && (
        <a href={n.url} target="_blank" rel="noreferrer" className="mt-1 inline-flex items-center gap-1 text-xs text-muted-foreground hover:text-foreground">
          Ayrıntı <ArrowUpRight className="size-3" />
        </a>
      )}
    </li>
  )
}

function TelegramBox() {
  const { data: channels } = useChannels()
  const actions = useAlertActions()
  const telegram = channels?.find((c) => c.name === "Telegram")

  return (
    <section>
      <SectionHeader kicker="Kanal" title="Telegram" />
      {telegram?.isConfigured ? (
        <div className="space-y-3">
          <p className="text-sm">
            <span className="mr-1.5 inline-block size-2 rounded-full bg-positive" />
            Bağlı. Alarmlar ve sabah özeti telefonuna da gelir.
          </p>
          <Button variant="outline" size="sm" onClick={() => actions.test.mutate()} disabled={actions.test.isPending}>
            <Send /> Deneme mesajı gönder
          </Button>
        </div>
      ) : (
        <div className="space-y-3 text-sm">
          <p>
            <span className="mr-1.5 inline-block size-2 rounded-full bg-muted-foreground/50" />
            Bağlı değil. Bildirimler yalnızca bu kutuda birikir.
          </p>
          <ol className="list-decimal space-y-1.5 pl-5 text-muted-foreground">
            <li>Telegram'da <b>@BotFather</b>'a <code>/newbot</code> yaz, bota bir ad ver; verdiği anahtarı kopyala.</li>
            <li>Yeni botuna bir mesaj at (bot sana ancak sen ona yazdıktan sonra yazabilir).</li>
            <li><b>@userinfobot</b>'a yaz; verdiği sayı senin sohbet kimliğin.</li>
            <li>
              Proje klasöründe şu iki komutu çalıştır (anahtar yalnızca bu bilgisayarda, user-secrets'ta durur):
              <pre className="mt-1.5 overflow-x-auto border border-rule bg-muted/40 p-2 font-mono text-[11px] text-foreground">
{`dotnet user-secrets set "Telegram:BotToken" "<anahtar>" --project src/FinanceManager.Api
dotnet user-secrets set "Telegram:ChatId" "<kimlik>" --project src/FinanceManager.Api`}
              </pre>
            </li>
            <li>Uygulamayı yeniden başlat (<code>.\start.ps1</code>).</li>
          </ol>
        </div>
      )}
    </section>
  )
}
