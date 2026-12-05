import { useState } from "react"
import { SectionHeader } from "@/components/dashboard/section-header"
import { DisclosureList } from "@/components/news/disclosure-list"
import { NewsWire } from "@/components/news/news-wire"
import { Skeleton } from "@/components/ui/skeleton"
import { useDisclosures, useNews } from "@/lib/queries"
import type { DisclosureScope } from "@/lib/types"
import { cn } from "@/lib/utils"

const scopes: { value: DisclosureScope; label: string; note: string }[] = [
  { value: "important", label: "Önemli", note: "Özel durum, yeni iş, kâr payı, sermaye artırımı… ve takip listendeki her şey" },
  { value: "watchlist", label: "Takip listem", note: "Sadece takip ettiğin şirketlerin bildirimleri" },
  { value: "all", label: "Tümü", note: "Devre kesici ve form güncellemeleri dahil her bildirim" },
]

const dayOptions = [1, 3, 7]

export function NewsPage() {
  const [scope, setScope] = useState<DisclosureScope>("important")
  const [days, setDays] = useState(1)
  const { data: disclosures, isLoading, isPlaceholderData } = useDisclosures(scope, days)
  const { data: news, isLoading: newsLoading } = useNews(80)

  return (
    <div className="space-y-10">
      <header>
        <div className="kicker text-brand">KAP ve haberler</div>
        <h1 className="headline mt-2 text-5xl">Gündem</h1>
        <p className="deck mt-2 max-w-2xl text-lg text-muted-foreground">
          Şirketlerin Kamuyu Aydınlatma Platformu'na yaptığı açıklamalar ve ekonomi haber bandı.
        </p>
      </header>

      <div className="grid gap-12 lg:grid-cols-12 lg:gap-0 lg:divide-x lg:divide-rule">
        <section className="lg:col-span-7 lg:pr-10">
          <SectionHeader kicker="Kamuyu Aydınlatma Platformu" title="KAP bildirimleri" />

          <div className="mb-5 flex flex-wrap items-baseline justify-between gap-4 border-b border-rule pb-3">
            <div className="flex gap-4 text-sm">
              {scopes.map((s) => (
                <button
                  key={s.value}
                  onClick={() => setScope(s.value)}
                  className={cn(
                    "border-b-2 pb-0.5 transition-colors",
                    scope === s.value ? "border-ink font-medium" : "border-transparent text-muted-foreground hover:text-foreground",
                  )}
                >
                  {s.label}
                </button>
              ))}
            </div>
            <div className="flex items-baseline gap-3 text-xs text-muted-foreground">
              Son
              {dayOptions.map((d) => (
                <button
                  key={d}
                  onClick={() => setDays(d)}
                  className={cn("font-mono", days === d ? "font-semibold text-foreground underline underline-offset-4" : "hover:text-foreground")}
                >
                  {d}
                </button>
              ))}
              gün
            </div>
          </div>
          <p className="-mt-3 mb-4 text-xs text-muted-foreground italic">{scopes.find((s) => s.value === scope)?.note}</p>

          <div className={cn("transition-opacity", isPlaceholderData && "opacity-50")}>
            {isLoading ? <Skeleton className="h-96" /> : <DisclosureList items={disclosures ?? []} />}
          </div>
        </section>

        <aside className="lg:col-span-5 lg:pl-8">
          <SectionHeader kicker="Haber bandı" title="Ekonomi" description="AA, Bloomberg HT, TRT Haber, Dünya" />
          {newsLoading ? <Skeleton className="h-96" /> : <NewsWire items={news ?? []} />}
          <p className="mt-3 text-[11px] text-muted-foreground italic">
            Yalnızca başlık ve bağlantı gösterilir; haberin tamamı kaynağın sitesindedir.
          </p>
        </aside>
      </div>
    </div>
  )
}
