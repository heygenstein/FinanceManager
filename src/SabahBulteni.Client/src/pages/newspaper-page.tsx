import { format, formatDistanceToNowStrict, parseISO } from "date-fns"
import { tr } from "date-fns/locale"
import { ChevronLeft, ChevronRight } from "lucide-react"
import { AnimatePresence, motion, useReducedMotion } from "motion/react"
import { useCallback, useEffect, useRef, useState, type ReactNode } from "react"
import { useSearchParams } from "react-router"
import { Skeleton } from "@/components/ui/skeleton"
import { formatPercent, formatPrice } from "@/lib/format"
import { useNewspaper } from "@/lib/queries"
import type { NewspaperEdition, NewspaperPage as Page, PageSection, Story } from "@/lib/types"
import { cn } from "@/lib/utils"
import { ReaderProvider, useOpenReader, useReaderLink } from "./newspaper-reader"

const sectionNames: Record<PageSection, string> = {
  front: "Manşet",
  technology: "Teknoloji",
  deals: "Fırsatlar",
  economy: "Ekonomi",
  sports: "Spor",
}

// Sayfa çevirme: yaprak sol kenarından (sırtından) döner.
// İleri: üstteki sayfa sola doğru kalkıp döner, altından yeni sayfa görünür.
// Geri: önceki sayfa soldan gelip mevcut sayfanın üstüne kapanır.
const flip = {
  enter: (dir: number) =>
    dir > 0 ? { rotateY: 0, zIndex: 0, opacity: 1, boxShadow: "0 1px 2px rgb(0 0 0 / 0.08)" } : { rotateY: -110, zIndex: 2, opacity: 1, boxShadow: "24px 0 60px -10px rgb(0 0 0 / 0.45)" },
  center: { rotateY: 0, zIndex: 1, opacity: 1, boxShadow: "0 1px 2px rgb(0 0 0 / 0.08), 0 18px 50px -20px rgb(0 0 0 / 0.35)" },
  exit: (dir: number) =>
    dir > 0 ? { rotateY: -110, zIndex: 2, opacity: 1, boxShadow: "24px 0 60px -10px rgb(0 0 0 / 0.45)" } : { rotateY: 0, zIndex: 0, opacity: 1, boxShadow: "0 1px 2px rgb(0 0 0 / 0.08)" },
}

// Sabah gazetesi: 8 sayfa. Ok tuşları, kenar düğmeleri, sayfa köşesi ya da parmakla kaydırarak çevrilir.
// Sayfa numarası adreste durur (?sayfa=3).
export function NewspaperPage() {
  const { data: edition, isLoading } = useNewspaper()
  const [params, setParams] = useSearchParams()
  const reduceMotion = useReducedMotion()
  const total = edition?.pages.length ?? 8
  const current = Math.min(Math.max(Number(params.get("sayfa")) || 1, 1), total)
  const [direction, setDirection] = useState(1)
  const touchStart = useRef<number | null>(null)

  const go = useCallback(
    (page: number) => {
      if (page < 1 || page > total || page === current) return
      setDirection(page > current ? 1 : -1)
      setParams(page === 1 ? {} : { sayfa: String(page) }, { replace: true })
      window.scrollTo({ top: 0, behavior: "smooth" })
    },
    [current, total, setParams],
  )

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      const target = e.target as HTMLElement
      if (target.closest("input, textarea, [contenteditable], [role=dialog]")) return
      if (e.key === "ArrowRight") go(current + 1)
      if (e.key === "ArrowLeft") go(current - 1)
    }
    window.addEventListener("keydown", onKey)
    return () => window.removeEventListener("keydown", onKey)
  }, [current, go])

  if (isLoading || !edition) return <PaperSkeleton />

  const page = edition.pages[current - 1]

  return (
    <ReaderProvider>
      <div className="relative">
      <SectionTabs pages={edition.pages} current={current} onGo={go} />

      <div
        className="relative [perspective:2600px]"
        onTouchStart={(e) => (touchStart.current = e.touches[0].clientX)}
        onTouchEnd={(e) => {
          if (touchStart.current === null) return
          const dx = e.changedTouches[0].clientX - touchStart.current
          touchStart.current = null
          if (Math.abs(dx) > 70) go(dx < 0 ? current + 1 : current - 1)
        }}
      >
        <AnimatePresence mode="popLayout" custom={direction} initial={false}>
          <motion.article
            key={current}
            custom={direction}
            variants={flip}
            initial="enter"
            animate="center"
            exit="exit"
            transition={{ duration: reduceMotion ? 0 : 0.75, ease: [0.645, 0.045, 0.355, 1] }}
            style={{ transformOrigin: "left center", backfaceVisibility: "hidden", transformStyle: "preserve-3d" }}
            className="relative w-full border border-rule bg-card px-5 pt-6 pb-14 md:px-10 md:pt-8"
          >
            {/* Sırt: yaprağın sol kenarındaki gölge */}
            <div aria-hidden className="pointer-events-none absolute inset-y-0 left-0 w-8 bg-gradient-to-r from-black/10 to-transparent" />
            <Masthead edition={edition} page={page} />
            {page.section === "front" ? (
              <FrontPage edition={edition} page={page} onGo={go} />
            ) : page.section === "deals" ? (
              <DealsPage page={page} />
            ) : (
              <SectionPage edition={edition} page={page} />
            )}
            <RunningFoot edition={edition} page={page} total={total} />
            {current < total && <PageCorner side="right" onClick={() => go(current + 1)} />}
            {current > 1 && <PageCorner side="left" onClick={() => go(current - 1)} />}
          </motion.article>
        </AnimatePresence>
      </div>

      <PageFooter current={current} total={total} onGo={go} />

      <TurnButton side="left" disabled={current === 1} onClick={() => go(current - 1)} />
      <TurnButton side="right" disabled={current === total} onClick={() => go(current + 1)} />
      </div>
    </ReaderProvider>
  )
}

function Masthead({ edition, page }: { edition: NewspaperEdition; page: Page }) {
  const date = parseISO(edition.date)
  const front = page.section === "front"
  return (
    <header className="mb-6 text-center">
      <div className="flex items-baseline justify-between font-mono text-[11px] text-muted-foreground uppercase">
        <span>Sayı {edition.issueNumber}</span>
        <span>{format(date, "d MMMM yyyy, EEEE", { locale: tr })}</span>
        <span>Sayfa {page.number}</span>
      </div>
      <div className={cn("mt-2 border-t-[3px] border-ink pt-2", front ? "rule-double-b pb-3" : "border-b border-ink pb-2")}>
        {front ? (
          <>
            <h1 className="headline text-6xl tracking-tight md:text-7xl">Sabah Bülteni</h1>
            <p className="deck mt-1 text-sm text-muted-foreground">Günün haberleri, tek gazetede · {edition.pages.length} sayfa · ← → ile ya da köşesinden çevir</p>
          </>
        ) : (
          <div className="flex items-baseline justify-between">
            <span className="headline text-xl text-muted-foreground">Sabah Bülteni</span>
            <h1 className="headline text-4xl tracking-tight md:text-5xl">{sectionNames[page.section]}</h1>
            <span className="headline text-xl text-muted-foreground">{page.number}</span>
          </div>
        )}
      </div>
    </header>
  )
}

// Sayfanın altında gazetedeki gibi künye satırı.
function RunningFoot({ edition, page, total }: { edition: NewspaperEdition; page: Page; total: number }) {
  return (
    <div className="absolute inset-x-5 bottom-4 flex justify-between border-t border-rule pt-2 font-mono text-[10px] text-muted-foreground uppercase md:inset-x-10">
      <span>Sabah Bülteni · {sectionNames[page.section]}</span>
      <span>{format(parseISO(edition.date), "d MMMM yyyy", { locale: tr })}</span>
      <span>
        {page.number} / {total}
      </span>
    </div>
  )
}

// Kıvrık sayfa köşesi: tıklayınca sayfa çevrilir.
function PageCorner({ side, onClick }: { side: "left" | "right"; onClick: () => void }) {
  return (
    <button
      onClick={onClick}
      aria-label={side === "right" ? "Sonraki sayfa" : "Önceki sayfa"}
      className={cn(
        "group absolute bottom-0 size-10 transition-all duration-300 hover:size-16",
        side === "right" ? "right-0" : "left-0",
      )}
    >
      <span
        className={cn(
          "absolute inset-0 bg-gradient-to-br from-muted to-background shadow-[-3px_-3px_8px_rgb(0_0_0/0.15)]",
          side === "right" ? "[clip-path:polygon(100%_0,0_100%,0_0)]" : "[clip-path:polygon(0_0,100%_0,100%_100%)]",
        )}
      />
      <span
        className={cn(
          "absolute inset-0 bg-background",
          side === "right" ? "[clip-path:polygon(100%_0,100%_100%,0_100%)]" : "[clip-path:polygon(0_0,0_100%,100%_100%)]",
        )}
      />
    </button>
  )
}

function SectionTabs({ pages, current, onGo }: { pages: Page[]; current: number; onGo: (n: number) => void }) {
  // Aynı bölümdeki sayfalar tek sekmede: "Teknoloji 2–3".
  const groups = pages.reduce<{ section: PageSection; first: number; last: number }[]>((acc, p) => {
    const last = acc.at(-1)
    if (last && last.section === p.section) last.last = p.number
    else acc.push({ section: p.section, first: p.number, last: p.number })
    return acc
  }, [])
  const active = pages[current - 1]?.section

  return (
    <nav className="mb-6 flex flex-wrap justify-center gap-x-6 gap-y-1 border-b border-ink py-2">
      {groups.map((g) => (
        <button
          key={g.first}
          onClick={() => onGo(g.first)}
          className={cn(
            "kicker text-[11px] transition-colors hover:text-foreground",
            active === g.section ? "text-brand underline decoration-2 underline-offset-[6px]" : "text-muted-foreground",
          )}
        >
          {sectionNames[g.section]} <span className="font-mono opacity-70">{g.first === g.last ? g.first : `${g.first}–${g.last}`}</span>
        </button>
      ))}
    </nav>
  )
}

// --- Sayfa düzenleri ---

function FrontPage({ edition, page, onGo }: { edition: NewspaperEdition; page: Page; onGo: (n: number) => void }) {
  const pageOf = (s: Story) =>
    edition.pages.find((p) => p.section !== "front" && [p.lead, ...p.stories, ...p.briefs].some((x) => x?.url === s.url))?.number

  return (
    <div className="space-y-8">
      {page.lead ? (
        <article className="grid gap-6 lg:grid-cols-12">
          <StoryPhoto story={page.lead} className="aspect-[16/9] lg:col-span-7" eager />
          <div className="flex flex-col justify-center lg:col-span-5">
            <Kicker story={page.lead} label="Manşet" />
            <h2 className="headline mt-2 text-4xl leading-[1.05] md:text-5xl">
              <StoryLink story={page.lead} />
            </h2>
            {page.lead.summary && <Summary story={page.lead} className="deck mt-3 text-lg" />}
            <Byline story={page.lead} />
          </div>
        </article>
      ) : (
        <p className="deck py-10 text-center text-muted-foreground">Haberler toplanıyor; birkaç dakika içinde gazete dolacak.</p>
      )}

      <MarketStrip edition={edition} />

      <section>
        <div className="kicker mb-3 border-t-2 border-ink pt-2 text-muted-foreground">Bölümlerden</div>
        <div className="grid gap-x-6 gap-y-8 sm:grid-cols-2 lg:grid-cols-4">
          {page.stories.map((s) => (
            <article key={s.url} className="flex flex-col">
              <StoryPhoto story={s} className="aspect-[3/2]" />
              <div className="mt-2 flex items-baseline justify-between gap-2">
                <span className="kicker text-[10px] text-brand">{sectionNames[sectionFor(s)]}</span>
                {pageOf(s) && (
                  <button onClick={() => onGo(pageOf(s)!)} className="font-mono text-[10px] text-muted-foreground hover:text-foreground hover:underline">
                    → sayfa {pageOf(s)}
                  </button>
                )}
              </div>
              <h3 className="headline mt-1 text-lg leading-snug">
                <StoryLink story={s} />
              </h3>
            </article>
          ))}
        </div>
      </section>
    </div>
  )
}

function SectionPage({ edition, page }: { edition: NewspaperEdition; page: Page }) {
  if (!page.lead)
    return <p className="deck py-16 text-center text-muted-foreground">Bu sayfa için bugün yeterli haber yok.</p>

  const hasSidebar = page.showMarkets || page.showRates || page.showKap || page.showIpo || page.briefs.length > 0

  return (
    <div className="space-y-8">
      <article className="grid gap-6 lg:grid-cols-12">
        <StoryPhoto story={page.lead} className="aspect-[16/9] lg:col-span-8" eager />
        <div className="lg:col-span-4">
          <Kicker story={page.lead} label={sectionNames[page.section]} />
          <h2 className="headline mt-2 text-3xl leading-[1.08] md:text-4xl">
            <StoryLink story={page.lead} />
          </h2>
          {page.lead.summary && <Summary story={page.lead} className="deck mt-3" />}
          <Byline story={page.lead} />
        </div>
      </article>

      <div className={cn("grid gap-10 border-t-2 border-ink pt-6", hasSidebar && "lg:grid-cols-12 lg:gap-0 lg:divide-x lg:divide-rule")}>
        <div className={cn("grid content-start gap-x-6 gap-y-8 sm:grid-cols-2", hasSidebar ? "lg:col-span-8 lg:pr-8" : "lg:grid-cols-3")}>
          {page.stories.map((s, i) => (
            <StoryCard key={s.url} story={s} wide={!hasSidebar && i === 0} />
          ))}
        </div>

        {hasSidebar && (
          <aside className="space-y-8 lg:col-span-4 lg:pl-8">
            {page.showMarkets && <MarketsBox edition={edition} />}
            {page.showRates && <RatesBox edition={edition} />}
            {page.showKap && <KapBox edition={edition} />}
            {page.showIpo && <IpoBox edition={edition} />}
            {page.briefs.length > 0 && <Briefs stories={page.briefs} />}
          </aside>
        )}
      </div>
    </div>
  )
}

// --- Haber parçaları ---

function StoryCard({ story, wide }: { story: Story; wide?: boolean }) {
  return (
    <article className={cn("flex flex-col", wide && "sm:col-span-2")}>
      <StoryPhoto story={story} className="aspect-[3/2]" />
      <Kicker story={story} className="mt-2" />
      <h3 className="headline mt-1 text-xl leading-snug">
        <StoryLink story={story} />
      </h3>
      {story.summary && <Summary story={story} className="mt-1.5 line-clamp-3 text-sm" />}
    </article>
  )
}

function Briefs({ stories }: { stories: Story[] }) {
  return (
    <section>
      <div className="kicker mb-2 border-b border-ink pb-1">Kısa kısa</div>
      <ul className="divide-y divide-rule">
        {stories.map((s) => (
          <li key={s.url} className="py-2">
            <h4 className="text-sm leading-snug font-medium">
              <StoryLink story={s} />
            </h4>
            <div className="mt-0.5 font-mono text-[10px] text-muted-foreground">
              {s.sources.map((x) => x.source).join(" · ")} · {ago(s.publishedAt)}
            </div>
          </li>
        ))}
      </ul>
    </section>
  )
}

function StoryLink({ story }: { story: Story }) {
  const link = useReaderLink(story)
  return (
    <a
      {...link}
      title={story.originalTitle ? `Özgün başlık: ${story.originalTitle}` : undefined}
      className="decoration-1 underline-offset-4 hover:underline"
    >
      {story.title}
    </a>
  )
}

function Kicker({ story, label, className }: { story: Story; label?: string; className?: string }) {
  return (
    <div className={cn("kicker flex items-center gap-2 text-[10px]", className)}>
      {label && <span className="text-brand">{label}</span>}
      {story.originalTitle && (
        <span className="border border-rule px-1 text-muted-foreground normal-case" title={`Özgün başlık: ${story.originalTitle}`}>
          çeviri
        </span>
      )}
      {story.sourceCount > 1 && (
        <span className="text-muted-foreground" title={story.sources.map((s) => s.source).join(", ")}>
          {story.sourceCount} kaynak
        </span>
      )}
    </div>
  )
}

function Byline({ story }: { story: Story }) {
  const open = useOpenReader()
  return (
    <div className="mt-4 flex flex-wrap items-center gap-x-2 gap-y-1 font-mono text-[11px] text-muted-foreground">
      <span>
        {story.sources.map((s) => s.source).join(" · ")} · {ago(story.publishedAt)}
      </span>
      <button type="button" onClick={() => open(story)} className="ml-1 font-sans text-xs font-medium text-brand hover:underline">
        Devamını oku →
      </button>
    </div>
  )
}

// Özete tıklamak da haberi açar.
function Summary({ story, className }: { story: Story; className?: string }) {
  const open = useOpenReader()
  return (
    <p onClick={() => open(story)} className={cn("cursor-pointer text-muted-foreground transition-colors hover:text-foreground", className)}>
      {story.summary}
    </p>
  )
}

// Fotoğrafa tıklamak da haberi açar.
// Fotoğraf haber sitesinin kendi sunucusundan gösterilir; tıklayınca haber açılır. Yüklenemezse kutu kaybolur (boş kutu kalmaz).
function StoryPhoto({ story, className, eager }: { story: Story; className?: string; eager?: boolean }) {
  const link = useReaderLink(story)
  const [failed, setFailed] = useState(false)
  if (!story.imageUrl || failed) return null
  return (
    <a {...link} aria-label={story.title} className={cn("block overflow-hidden bg-muted", className)}>
      <img
        src={story.imageUrl}
        alt=""
        loading={eager ? "eager" : "lazy"}
        referrerPolicy="no-referrer"
        onError={() => setFailed(true)}
        className="size-full object-cover grayscale-[15%] sepia-[8%] transition duration-500 hover:scale-[1.02] hover:grayscale-0 hover:sepia-0"
      />
    </a>
  )
}

// --- Ekonomi kutuları ---

function MarketStrip({ edition }: { edition: NewspaperEdition }) {
  return (
    <section className="border-y border-ink py-3">
      <div className="flex flex-wrap items-baseline gap-x-3">
        <span className="kicker text-brand">Piyasalar</span>
        <span className="headline text-lg">{edition.marketHeadline}</span>
      </div>
      <div className="mt-2 grid grid-cols-2 gap-x-6 gap-y-1 sm:grid-cols-3 lg:grid-cols-6">
        {edition.quotes.slice(0, 6).map((q) => (
          <div key={q.symbol} className="flex items-baseline justify-between gap-2 text-sm">
            <span className="truncate text-muted-foreground">{q.name}</span>
            <Change value={q.changePercent} />
          </div>
        ))}
      </div>
    </section>
  )
}

function MarketsBox({ edition }: { edition: NewspaperEdition }) {
  return (
    <section>
      <div className="kicker mb-1 border-b border-ink pb-1">Piyasalar</div>
      <p className="headline text-lg leading-snug">{edition.marketHeadline}</p>
      {edition.marketParagraph && <p className="mt-1 text-sm text-muted-foreground">{edition.marketParagraph}</p>}
      <table className="mt-3 w-full text-sm">
        <tbody className="divide-y divide-rule">
          {edition.quotes.map((q) => (
            <tr key={q.symbol}>
              <td className="py-1">{q.name}</td>
              <td className="py-1 text-right font-mono text-xs">{formatPrice(q.price, q.currency)}</td>
              <td className="w-20 py-1 text-right">
                <Change value={q.changePercent} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}

function RatesBox({ edition }: { edition: NewspaperEdition }) {
  const rates = edition.rates?.rates.filter((r) => ["USD", "EUR", "GBP", "CHF"].includes(r.currencyCode)) ?? []
  if (!rates.length) return null
  return (
    <section>
      <div className="kicker mb-1 flex justify-between border-b border-ink pb-1">
        <span>TCMB kurları</span>
        <span className="font-mono text-muted-foreground normal-case">{format(parseISO(edition.rates!.date), "d MMM", { locale: tr })}</span>
      </div>
      <table className="w-full text-sm">
        <thead>
          <tr className="text-[10px] text-muted-foreground uppercase">
            <th className="py-1 text-left font-normal" />
            <th className="py-1 text-right font-normal">Alış</th>
            <th className="py-1 text-right font-normal">Satış</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-rule font-mono text-xs">
          {rates.map((r) => (
            <tr key={r.currencyCode}>
              <td className="py-1 font-sans text-sm">{r.currencyCode}</td>
              <td className="py-1 text-right">{r.forexBuying?.toLocaleString("tr-TR", { minimumFractionDigits: 4 }) ?? "—"}</td>
              <td className="py-1 text-right">{r.forexSelling?.toLocaleString("tr-TR", { minimumFractionDigits: 4 }) ?? "—"}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}

function KapBox({ edition }: { edition: NewspaperEdition }) {
  return (
    <section>
      <div className="kicker mb-1 border-b border-ink pb-1">KAP'tan önemli bildirimler</div>
      {!edition.kap.length ? (
        <p className="text-sm text-muted-foreground italic">Son 24 saatte önemli bildirim yok.</p>
      ) : (
        <ul className="divide-y divide-rule">
          {edition.kap.map((d) => (
            <li key={d.id} className="py-1.5 text-sm">
              <span className="font-mono text-xs font-semibold">{d.stockCodes[0] ?? d.company.split(" ")[0]}</span>{" "}
              <a href={d.url} target="_blank" rel="noreferrer" className="hover:underline">
                {d.subject}
              </a>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

function IpoBox({ edition }: { edition: NewspaperEdition }) {
  const { ipo } = edition
  return (
    <section>
      <div className="kicker mb-1 border-b border-ink pb-1">Halka arz</div>
      <p className="text-sm">
        SPK'da incelemede <b>{ipo.inReview}</b> başvuru var.
      </p>
      {ipo.approvals.length > 0 && <p className="mt-1 text-sm">Onaylananlar: {ipo.approvals.join(", ")}</p>}
      {ipo.newApplications.length > 0 && <p className="mt-1 text-sm">Yeni başvurular: {ipo.newApplications.join(", ")}</p>}
    </section>
  )
}

function Change({ value }: { value: number }) {
  return <span className={cn("font-mono text-xs", value > 0 ? "text-positive" : value < 0 ? "text-negative" : "text-muted-foreground")}>{formatPercent(value)}</span>
}

// --- Sayfa çevirme ---

function PageFooter({ current, total, onGo }: { current: number; total: number; onGo: (n: number) => void }) {
  return (
    <footer className="mt-12 flex items-center justify-between border-t border-ink pt-3 font-mono text-xs text-muted-foreground">
      <button disabled={current === 1} onClick={() => onGo(current - 1)} className="hover:text-foreground disabled:opacity-30">
        ← önceki sayfa
      </button>
      <div className="flex gap-1.5">
        {Array.from({ length: total }, (_, i) => i + 1).map((n) => (
          <button
            key={n}
            aria-label={`Sayfa ${n}`}
            onClick={() => onGo(n)}
            className={cn("size-6 border text-[11px]", n === current ? "border-ink bg-ink text-background" : "border-rule hover:border-ink")}
          >
            {n}
          </button>
        ))}
      </div>
      <button disabled={current === total} onClick={() => onGo(current + 1)} className="hover:text-foreground disabled:opacity-30">
        sonraki sayfa →
      </button>
    </footer>
  )
}

function TurnButton({ side, disabled, onClick }: { side: "left" | "right"; disabled: boolean; onClick: () => void }) {
  if (disabled) return null
  const Icon = side === "left" ? ChevronLeft : ChevronRight
  return (
    <button
      onClick={onClick}
      aria-label={side === "left" ? "Önceki sayfa" : "Sonraki sayfa"}
      className={cn(
        "fixed top-1/2 z-20 hidden -translate-y-1/2 border border-rule bg-background/80 p-2 text-muted-foreground backdrop-blur transition hover:border-ink hover:text-foreground xl:block",
        side === "left" ? "left-4" : "right-4",
      )}
    >
      <Icon className="size-5" />
    </button>
  )
}

function PaperSkeleton() {
  return (
    <div className="space-y-6">
      <Skeleton className="mx-auto h-16 w-80" />
      <div className="grid gap-6 lg:grid-cols-12">
        <Skeleton className="aspect-[16/9] lg:col-span-7" />
        <div className="space-y-3 lg:col-span-5">
          <Skeleton className="h-10" />
          <Skeleton className="h-10 w-3/4" />
          <Skeleton className="h-24" />
        </div>
      </div>
    </div>
  )
}

const sectionFor = (s: Story): PageSection =>
  (
    {
      Technology: "technology",
      WorldEconomy: "economy",
      Economy: "economy",
      Sports: "sports",
      Deals: "deals",
    } as const
  )[s.section]

// --- Fırsatlar ---

const stores = /(Hepsiburada|Trendyol|Amazon|n11|MediaMarkt|Teknosa|Vatan|Pazarama|Çiçeksepeti|İtopya|İncehesap|Apple|Samsung|Xiaomi|Steam|Epic Games)/i

// "Kingston 1 TB NVMe SSD (2.149 TRY)" -> ürün adı ve fiyat ayrı.
function parseDeal(story: Story) {
  const match = story.title.match(/s*(([d.,]+)s*TRY)s*$/)
  return {
    name: match ? story.title.slice(0, match.index) : story.title,
    // Haber başlığında: "Galaxy S26+ 256 GB, 68.499 TL’ye indi"
    price: match ? `${match[1]} TL` : headlinePrice(story.title),
    store: `${story.title} ${story.summary ?? ""}`.match(stores)?.[1] ?? null,
  }
}

const headlinePrice = (title: string) => {
  const m = title.match(/([\d.]+(?:,\d+)?)\s*TL['’]?(?:ye|ya|den|dan)\s+(?:indi|düştü)/i)
  return m ? `${m[1]} TL` : null
}

function DealsPage({ page }: { page: Page }) {
  const deals = [page.lead, ...page.stories, ...page.briefs].filter((s): s is Story => !!s)
  if (!deals.length) return <p className="deck py-16 text-center text-muted-foreground">Bugün teknolojik ürünlerde öne çıkan bir fırsat yok.</p>

  return (
    <div>
      <p className="deck mb-6 text-muted-foreground">
        Teknolojik ürünlerde son 24 saatin fırsatları. Fiyatlar paylaşıldığı anki fiyatlardır; stoklar ve kodlar çabuk tükenir, almadan önce
        mağazada kontrol et.
      </p>
      <div className="grid gap-x-6 gap-y-8 sm:grid-cols-2 lg:grid-cols-3">
        {deals.map((story) => {
          const deal = parseDeal(story)
          return (
            <article key={story.url} className="flex flex-col border-t-2 border-ink pt-3">
              {story.imageUrl && (
                <DealLink story={story}>
                  <DealPhoto src={story.imageUrl} />
                </DealLink>
              )}
              <div className="mt-2 flex items-baseline justify-between gap-3">
                <span className="kicker text-[10px] text-brand">{deal.store ?? story.sources[0]?.source}</span>
                <span className="font-mono text-[10px] text-muted-foreground">{ago(story.publishedAt)}</span>
              </div>
              <h3 className="headline mt-1 text-lg leading-snug">
                <DealLink story={story}>{deal.name}</DealLink>
              </h3>
              {deal.price && <div className="headline mt-1 text-2xl text-positive">{deal.price}</div>}
              {story.summary && <p className="mt-1 line-clamp-2 text-sm text-muted-foreground">{story.summary}</p>}
            </article>
          )
        })}
      </div>
    </div>
  )
}

function DealLink({ story, children }: { story: Story; children: ReactNode }) {
  const link = useReaderLink(story)
  return (
    <a {...link} className="hover:underline">
      {children}
    </a>
  )
}

// Ürün fotoğrafları beyaz zeminli; kırpılmadan sığdırılır.
function DealPhoto({ src }: { src: string }) {
  const [failed, setFailed] = useState(false)
  if (failed) return null
  return (
    <div className="flex aspect-[4/3] items-center justify-center overflow-hidden bg-white p-3">
      <img src={src} alt="" loading="lazy" referrerPolicy="no-referrer" onError={() => setFailed(true)} className="max-h-full max-w-full object-contain" />
    </div>
  )
}

const ago = (iso: string) => formatDistanceToNowStrict(parseISO(iso), { locale: tr, addSuffix: true })
