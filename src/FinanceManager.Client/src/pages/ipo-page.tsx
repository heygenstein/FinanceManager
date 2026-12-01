import { format, parseISO } from "date-fns"
import { tr } from "date-fns/locale"
import { ArrowUpRight, Search } from "lucide-react"
import { useMemo, useState } from "react"
import { SectionHeader } from "@/components/dashboard/section-header"
import { DisclosureList } from "@/components/news/disclosure-list"
import { Skeleton } from "@/components/ui/skeleton"
import { useIpoBoard } from "@/lib/queries"
import type { IpoApplicationView } from "@/lib/types"
import { cn } from "@/lib/utils"

const day = (iso: string) => format(parseISO(iso), "d MMM yyyy", { locale: tr })

type SortKey = "newest" | "longest"

export function IpoPage() {
  const { data: board, isLoading } = useIpoBoard()
  const [query, setQuery] = useState("")
  const [sort, setSort] = useState<SortKey>("newest")

  const inReview = useMemo(() => {
    const q = query.trim().toLocaleLowerCase("tr-TR")
    const list = (board?.inReview ?? []).filter((a) => q === "" || a.company.toLocaleLowerCase("tr-TR").includes(q))
    return sort === "longest" ? [...list].sort((a, b) => b.daysInReview - a.daysInReview) : list
  }, [board, query, sort])

  const maxDays = Math.max(1, ...(board?.inReview.map((a) => a.daysInReview) ?? [1]))
  const median = useMemo(() => {
    const days = (board?.inReview ?? []).map((a) => a.daysInReview).sort((a, b) => a - b)
    return days.length === 0 ? null : days[Math.floor(days.length / 2)]
  }, [board])

  return (
    <div className="space-y-10">
      <header>
        <div className="kicker text-brand">Halka arz</div>
        <h1 className="headline mt-2 text-5xl">Halka arz masası</h1>
        <p className="deck mt-2 max-w-2xl text-lg text-muted-foreground">
          SPK'ya başvuran şirketler, bültenlerde çıkan onaylar ve KAP'taki halka arz adımları.
        </p>
      </header>

      {isLoading || !board ? (
        <Skeleton className="h-96" />
      ) : (
        <>
          {/* Rakamlarla */}
          <div className="grid grid-cols-2 gap-y-6 border-y border-ink py-5 lg:grid-cols-4 lg:divide-x lg:divide-rule">
            <Figure label="İncelemede" value={board.inReview.length} note="SPK başvuru listesinde" />
            <Figure label="Onaylanan" value={board.approved.length} note="son 180 günde, taranan bültenlerde" />
            <Figure label="Listeden çıkan" value={board.leftTheList.length} note="son 180 gün (onay ya da geri çekilme)" />
            <Figure label="Ortanca bekleme" value={median} suffix=" gün" note="incelemedeki başvurular" />
          </div>

          <div className="grid gap-12 lg:grid-cols-12 lg:gap-0 lg:divide-x lg:divide-rule">
            <div className="space-y-10 lg:col-span-7 lg:pr-10">
              <section>
                <SectionHeader kicker="SPK bülteni" title="Onay alanlar" />
                {board.approved.length === 0 ? (
                  <p className="deck text-muted-foreground">
                    Taranan son {board.recentBulletins.length} bültende, başvuru listesindeki şirketlerden hiçbiri için onay çıkmadı.
                    Yeni bülten yayımlandıkça kendiliğinden kontrol edilir.
                  </p>
                ) : (
                  <ul className="divide-y divide-rule">
                    {board.approved.map((a) => (
                      <li key={a.id} className="flex items-baseline gap-3 py-2.5">
                        <span className="headline flex-1 text-lg">{a.company}</span>
                        <a href={a.approvalBulletinUrl ?? "#"} target="_blank" rel="noreferrer" className="inline-flex items-center gap-1 font-mono text-xs text-muted-foreground hover:text-foreground">
                          Bülten {a.approvalBulletinNo} · {a.approvedOn && day(a.approvedOn)} <ArrowUpRight className="size-3" />
                        </a>
                      </li>
                    ))}
                  </ul>
                )}
              </section>

              <section>
                <SectionHeader kicker="SPK başvuru listesi" title="İncelemedeki başvurular" description="Başvuru tarihinden bu yana geçen süre çubukla gösterilir." />
                <div className="mb-3 flex flex-wrap items-center gap-x-6 gap-y-2">
                  <label className="flex min-w-56 flex-1 items-center gap-2 border-b border-ink/40 pb-1 focus-within:border-ink">
                    <Search className="size-4 text-muted-foreground" />
                    <input
                      value={query}
                      onChange={(e) => setQuery(e.target.value)}
                      placeholder="Şirket ara…"
                      className="w-full bg-transparent text-sm outline-none placeholder:text-muted-foreground/70"
                    />
                  </label>
                  <div className="flex gap-4 text-sm">
                    {(["newest", "longest"] as const).map((k) => (
                      <button
                        key={k}
                        onClick={() => setSort(k)}
                        className={cn("border-b-2 pb-0.5", sort === k ? "border-ink font-medium" : "border-transparent text-muted-foreground hover:text-foreground")}
                      >
                        {k === "newest" ? "En yeni başvuru" : "En uzun bekleyen"}
                      </button>
                    ))}
                  </div>
                </div>
                <ApplicationTable items={inReview} maxDays={maxDays} />
              </section>
            </div>

            <aside className="space-y-10 lg:col-span-5 lg:pl-8">
              <section>
                <SectionHeader kicker="KAP" title="Süreçteki adımlar" description="Pay satış bilgi formu, izahname, fiyat tespit raporu… (son 30 gün)" />
                <DisclosureList items={board.kapActivity} compact />
              </section>

              {board.leftTheList.length > 0 && (
                <section>
                  <SectionHeader kicker="SPK başvuru listesi" title="Listeden çıkanlar" />
                  <ul className="divide-y divide-rule text-sm">
                    {board.leftTheList.map((a) => (
                      <li key={a.id} className="flex items-baseline py-2">
                        <span>{a.company}</span>
                        <span className="dot-leader" />
                        <span className="font-mono text-xs text-muted-foreground">{a.removedAt && day(a.removedAt)}</span>
                      </li>
                    ))}
                  </ul>
                </section>
              )}

              <section>
                <SectionHeader kicker="Künye" title="Taranan bültenler" />
                <ul className="divide-y divide-rule text-sm">
                  {board.recentBulletins.map((b) => (
                    <li key={b.no}>
                      <a href={b.url} target="_blank" rel="noreferrer" className="group flex items-baseline py-1.5">
                        <span className="font-mono text-xs">{b.no}</span>
                        <span className="dot-leader" />
                        <span className="text-xs text-muted-foreground">{b.hasShareIssues ? "pay ihracı var · " : ""}{day(b.date)}</span>
                        <ArrowUpRight className="ml-1 size-3 self-center text-muted-foreground opacity-0 group-hover:opacity-100" />
                      </a>
                    </li>
                  ))}
                </ul>
                <p className="mt-3 text-[11px] leading-relaxed text-muted-foreground italic">
                  Onay tespiti: bültenin yalnızca "izahname / ihraç belgesi onaylanan" bölümü okunur ve başvuru listesindeki şirket adları aranır.
                  Halka arz fiyatı ve talep toplama tarihleri izahnamede yer alır; KAP bağlantılarından ulaşılabilir.
                </p>
              </section>
            </aside>
          </div>
        </>
      )}
    </div>
  )
}

function Figure({ label, value, suffix = "", note }: { label: string; value: number | null; suffix?: string; note: string }) {
  return (
    <div className="pr-4 lg:px-6 lg:first:pl-0 lg:last:pr-0">
      <div className="kicker text-muted-foreground">{label}</div>
      <div className="mt-1 font-mono text-3xl font-medium tabular">
        {value ?? "—"}
        <span className="text-base text-muted-foreground">{value !== null && suffix}</span>
      </div>
      <div className="mt-1 text-xs text-muted-foreground">{note}</div>
    </div>
  )
}

// Başvurular: şirket ........ başvuru tarihi | bekleme çubuğu (taralı) | gün
function ApplicationTable({ items, maxDays }: { items: IpoApplicationView[]; maxDays: number }) {
  if (items.length === 0) return <p className="deck py-6 text-center text-muted-foreground">Eşleşen başvuru yok.</p>
  return (
    <table className="w-full text-sm">
      <thead>
        <tr className="kicker border-b border-ink text-left text-[10px] text-muted-foreground">
          <th className="py-1.5 font-semibold">Şirket</th>
          <th className="py-1.5 text-right font-semibold">Başvuru</th>
          <th className="hidden py-1.5 pl-4 font-semibold sm:table-cell" style={{ width: "13rem" }}>Bekleme</th>
        </tr>
      </thead>
      <tbody>
        {items.map((a) => (
          <tr key={a.id} className="border-b border-rule">
            <td className="py-1.5 pr-3">{a.company}</td>
            <td className="py-1.5 text-right font-mono text-xs whitespace-nowrap text-muted-foreground tabular">{day(a.appliedOn)}</td>
            <td className="hidden py-1.5 pl-4 sm:table-cell">
              <div className="flex items-center gap-2">
                <div className="h-2 min-w-28 flex-1">
                  <div
                    className="h-full border border-ink/60"
                    style={{
                      width: `${(a.daysInReview / maxDays) * 100}%`,
                      background: "repeating-linear-gradient(135deg, var(--ink) 0 1px, transparent 1px 4px)",
                    }}
                  />
                </div>
                <span className="w-12 text-right font-mono text-xs tabular">{a.daysInReview} g</span>
              </div>
            </td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
