import { format, parseISO } from "date-fns"
import { tr } from "date-fns/locale"
import { ArrowUpRight, Loader2, Mail, Send, X } from "lucide-react"
import { useEffect, useState } from "react"
import { toast } from "sonner"
import { SectionHeader } from "@/components/dashboard/section-header"
import { Button } from "@/components/ui/button"
import { Skeleton } from "@/components/ui/skeleton"
import { useNewsletterActions, useNewsletterIssues, useNewsletterStatus, useSubscribers } from "@/lib/queries"
import { cn } from "@/lib/utils"

export function NewsletterPage() {
  const { data: status } = useNewsletterStatus()

  return (
    <div className="space-y-10">
      <header>
        <div className="kicker text-brand">Bülten</div>
        <h1 className="headline mt-2 text-5xl">Arkadaş baskısı</h1>
        <p className="deck mt-2 max-w-2xl text-lg text-muted-foreground">
          Her sabah {status?.sendAt.slice(0, 5) ?? "08:30"}'da listedeki arkadaşlarına e-postayla giden Sabah Bülteni. Hesap defterin ve takip
          listen bu baskıya girmez; içinde fotoğraflı dünya teknoloji haberleri, ekonomi (piyasalar, TCMB, KAP, halka arz ve dünyadan haberler), spor ve teknolojik ürün fırsatları var.
        </p>
      </header>

      <StatusStrip />

      <div className="grid gap-12 lg:grid-cols-12 lg:gap-0 lg:divide-x lg:divide-rule">
        <div className="space-y-10 lg:col-span-7 lg:pr-10">
          <Subscribers />
          <Issues />
        </div>
        <aside className="space-y-10 lg:col-span-5 lg:pl-8">
          <Actions />
          <EmailSetup />
        </aside>
      </div>
    </div>
  )
}

function StatusStrip() {
  const { data: s } = useNewsletterStatus()
  if (!s) return <Skeleton className="h-20" />
  const today = s.today
  return (
    <div className="grid grid-cols-2 gap-y-5 border-y border-ink py-4 lg:grid-cols-4 lg:divide-x lg:divide-rule">
      <Figure label="E-posta" value={s.emailConfigured ? "Bağlı" : "Ayarlı değil"} note={s.fromAddress ?? "Gmail kurulumu gerekli"} ok={s.emailConfigured} />
      <Figure label="Aktif abone" value={String(s.activeSubscribers)} note="her biri ayrı e-posta alır" />
      <Figure label="Gönderim saati" value={s.sendAt.slice(0, 5)} note="geç açılırsa 12:00'ye kadar" />
      <Figure
        label="Bugünün sayısı"
        value={today ? (today.finishedAt ? "Gönderildi" : "Gönderiliyor") : "Henüz gitmedi"}
        note={today ? `${today.sentCount} başarılı${today.failedCount ? `, ${today.failedCount} başarısız` : ""}` : "bilgisayar açık olmalı"}
        ok={!!today?.finishedAt}
      />
    </div>
  )
}

function Figure({ label, value, note, ok }: { label: string; value: string; note: string; ok?: boolean }) {
  return (
    <div className="pr-4 lg:px-6 lg:first:pl-0 lg:last:pr-0">
      <div className="kicker text-muted-foreground">{label}</div>
      <div className={cn("headline mt-1 text-2xl", ok === true && "text-positive", ok === false && "text-muted-foreground")}>{value}</div>
      <div className="mt-0.5 truncate text-xs text-muted-foreground">{note}</div>
    </div>
  )
}

function Subscribers() {
  const { data: subscribers, isLoading } = useSubscribers()
  const actions = useNewsletterActions()
  const [email, setEmail] = useState("")
  const [name, setName] = useState("")

  const add = () =>
    actions.add.mutate(
      { email, name },
      {
        onSuccess: () => {
          toast.success(`${email} listeye eklendi`)
          setEmail("")
          setName("")
        },
        onError: (e) => toast.error(e.message),
      },
    )

  return (
    <section>
      <SectionHeader kicker="Okurlar" title="Abone listesi" description="Adresler yalnızca bu bilgisayardaki veritabanında durur; kimse diğerlerini görmez." />

      <form
        className="mb-5 flex flex-wrap items-end gap-4"
        onSubmit={(e) => {
          e.preventDefault()
          if (email.trim()) add()
        }}
      >
        <label className="flex min-w-56 flex-1 flex-col gap-1">
          <span className="kicker text-muted-foreground">E-posta</span>
          <input
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            type="email"
            placeholder="arkadas@ornek.com"
            className="border-b border-ink/40 bg-transparent pb-1 text-sm outline-none focus:border-ink"
          />
        </label>
        <label className="flex w-40 flex-col gap-1">
          <span className="kicker text-muted-foreground">Ad (isteğe bağlı)</span>
          <input
            value={name}
            onChange={(e) => setName(e.target.value)}
            placeholder="Ali"
            className="border-b border-ink/40 bg-transparent pb-1 text-sm outline-none focus:border-ink"
          />
        </label>
        <Button type="submit" disabled={actions.add.isPending || !email.trim()}>
          {actions.add.isPending && <Loader2 className="size-4 animate-spin" />}
          Ekle
        </Button>
      </form>

      {isLoading ? (
        <Skeleton className="h-32" />
      ) : !subscribers?.length ? (
        <p className="deck text-muted-foreground">Liste boş. Bülteni almak isteyen arkadaşlarının adreslerini yukarıdan ekle.</p>
      ) : (
        <ul className="divide-y divide-rule">
          {subscribers.map((s) => (
            <li key={s.id} className={cn("group flex items-baseline gap-3 py-2", !s.isActive && "opacity-50")}>
              <Mail className="size-3.5 self-center text-muted-foreground" />
              <span className="text-sm">{s.name ? <><b className="font-medium">{s.name}</b> · </> : null}{s.email}</span>
              <span className="dot-leader" />
              <button
                onClick={() => actions.toggle.mutate({ id: s.id, isActive: !s.isActive })}
                className="kicker text-[10px] text-muted-foreground underline-offset-2 hover:text-foreground hover:underline"
              >
                {s.isActive ? "Duraklat" : "Etkinleştir"}
              </button>
              <button aria-label="Listeden çıkar" onClick={() => actions.remove.mutate(s.id)} className="text-muted-foreground opacity-0 group-hover:opacity-100 hover:text-negative focus-visible:opacity-100">
                <X className="size-3.5" />
              </button>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

function Issues() {
  const { data: issues } = useNewsletterIssues()
  return (
    <section>
      <SectionHeader kicker="Arşiv" title="Gönderilen sayılar" />
      {!issues?.length ? (
        <p className="deck text-muted-foreground">Henüz sayı gönderilmedi.</p>
      ) : (
        <ul className="divide-y divide-rule text-sm">
          {issues.map((i) => (
            <li key={i.date} className="flex items-baseline py-2">
              <span className="font-mono text-xs">Sayı {i.issueNumber}</span>
              <span className="ml-3 text-muted-foreground">{format(parseISO(i.date), "d MMMM yyyy, EEEE", { locale: tr })}</span>
              <span className="dot-leader" />
              <span className="font-mono text-xs">
                {i.sentCount} kişi{i.failedCount ? <span className="text-negative"> · {i.failedCount} hata</span> : null}
              </span>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

function Actions() {
  const { data: status } = useNewsletterStatus()
  const actions = useNewsletterActions()
  const [confirming, setConfirming] = useState(false)

  // "Herkese gönder" iki adımlı: önce onay sorulur, 6 saniye içinde onaylanmazsa vazgeçilir.
  useEffect(() => {
    if (!confirming) return
    const id = setTimeout(() => setConfirming(false), 6000)
    return () => clearTimeout(id)
  }, [confirming])

  return (
    <section>
      <SectionHeader kicker="Masa" title="Önizle ve gönder" />
      <div className="space-y-3">
        <a
          href="/api/newsletter/preview"
          target="_blank"
          rel="noreferrer"
          className="flex items-center justify-between border border-ink px-3 py-2 text-sm hover:bg-accent"
        >
          Bugünün baskısını önizle <ArrowUpRight className="size-4" />
        </a>
        <Button variant="outline" className="w-full justify-between" onClick={() => actions.test.mutate()} disabled={actions.test.isPending || !status?.emailConfigured}>
          Bana deneme gönder {actions.test.isPending ? <Loader2 className="size-4 animate-spin" /> : <Send className="size-4" />}
        </Button>
        <Button
          className="w-full justify-between"
          variant={confirming ? "destructive" : "default"}
          disabled={actions.sendNow.isPending || !status?.emailConfigured || !status?.activeSubscribers || !!status?.today}
          onClick={() => {
            if (!confirming) return setConfirming(true)
            setConfirming(false)
            actions.sendNow.mutate()
          }}
        >
          {confirming ? `Emin misin? ${status?.activeSubscribers} kişiye gidecek` : "Bugünün sayısını şimdi herkese gönder"}
          {actions.sendNow.isPending ? <Loader2 className="size-4 animate-spin" /> : <Mail className="size-4" />}
        </Button>
        <p className="text-xs text-muted-foreground italic">
          Bülten her sabah kendiliğinden gider; bu düğme yalnızca beklemeden göndermek için. Aynı gün ikinci kez gönderilmez.
        </p>
      </div>
    </section>
  )
}

function EmailSetup() {
  const { data: status } = useNewsletterStatus()
  if (status?.emailConfigured)
    return (
      <section>
        <SectionHeader kicker="Kanal" title="Gmail" />
        <p className="text-sm">
          <span className="mr-1.5 inline-block size-2 rounded-full bg-positive" />
          Bağlı: bülten <b>{status.fromAddress}</b> adresinden gider.
        </p>
      </section>
    )

  return (
    <section>
      <SectionHeader kicker="Kurulum" title="Gmail bağlantısı" />
      <ol className="list-decimal space-y-1.5 pl-5 text-sm text-muted-foreground">
        <li>Google hesabında <b>2 adımlı doğrulama</b> açık olmalı.</li>
        <li>
          <b>myaccount.google.com/apppasswords</b> adresinden "Sabah Bülteni" adında bir <b>uygulama şifresi</b> oluştur (16 harf). Normal Gmail
          şifren DEĞİL.
        </li>
        <li>
          Proje klasöründe şu iki komutu çalıştır (şifre yalnızca bu bilgisayarda, user-secrets'ta durur; repoya girmez):
          <pre className="mt-1.5 overflow-x-auto border border-rule bg-muted/40 p-2 font-mono text-[11px] text-foreground">
{`dotnet user-secrets set "Email:Username" "<gmail adresin>" --project src/SabahBulteni.Api
dotnet user-secrets set "Email:Password" "<uygulama şifresi>" --project src/SabahBulteni.Api`}
          </pre>
        </li>
        <li>Uygulamayı yeniden başlat, sonra "Bana deneme gönder" ile kontrol et.</li>
      </ol>
      <p className="mt-3 text-xs text-muted-foreground italic">
        İlk e-postalar arkadaşlarının spam klasörüne düşebilir; "spam değil" işaretlemeleri yeterli. Gmail günde ~500 alıcıya izin verir.
      </p>
    </section>
  )
}
