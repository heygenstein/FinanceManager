import { formatDistanceToNowStrict, parseISO } from "date-fns"
import { tr } from "date-fns/locale"
import { ExternalLink, X } from "lucide-react"
import { AnimatePresence, motion, useReducedMotion } from "motion/react"
import { createContext, useContext, useEffect, useRef, useState, type MouseEvent, type ReactNode } from "react"
import { Skeleton } from "@/components/ui/skeleton"
import { useArticle } from "@/lib/queries"
import type { ArticleView, Story } from "@/lib/types"
import { cn } from "@/lib/utils"

// Gazetede bir habere tıklayınca sayfadan çıkmadan okunur. Ctrl/Cmd ya da orta tık ile kaynağın sitesi açılır.
const ReaderContext = createContext<(story: Story) => void>(() => {})

export function ReaderProvider({ children }: { children: ReactNode }) {
  const [story, setStory] = useState<Story | null>(null)
  return (
    <ReaderContext.Provider value={setStory}>
      {children}
      <AnimatePresence>{story && <ArticleReader key={story.url} story={story} onClose={() => setStory(null)} />}</AnimatePresence>
    </ReaderContext.Provider>
  )
}

// <a> olarak kalır (adres görünür, yeni sekmede açılabilir); sıradan tıklama okuma panelini açar.
export function useReaderLink(story: Story) {
  const open = useContext(ReaderContext)
  return {
    href: story.url,
    target: "_blank",
    rel: "noreferrer",
    onClick: (e: MouseEvent) => {
      if (e.ctrlKey || e.metaKey || e.shiftKey || e.button !== 0) return
      e.preventDefault()
      open(story)
    },
  }
}

function ArticleReader({ story, onClose }: { story: Story; onClose: () => void }) {
  const { data, isLoading, isError } = useArticle(story.url)
  const reduceMotion = useReducedMotion()
  const panel = useRef<HTMLDivElement>(null)

  // Açıkken arka sayfa kaymaz, Esc kapatır; ok tuşları gazeteyi çevirmesin diye odak panelde.
  useEffect(() => {
    panel.current?.focus()
    const overflow = document.body.style.overflow
    document.body.style.overflow = "hidden"
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose()
    window.addEventListener("keydown", onKey)
    return () => {
      document.body.style.overflow = overflow
      window.removeEventListener("keydown", onKey)
    }
  }, [onClose])

  const article: Partial<ArticleView> = data ?? {}
  const image = article.imageUrl ?? story.imageUrl
  const translated = !!story.originalTitle || !!article.translated

  return (
    <div className="fixed inset-0 z-50">
      <motion.div
        className="absolute inset-0 bg-black/45"
        initial={{ opacity: 0 }}
        animate={{ opacity: 1 }}
        exit={{ opacity: 0 }}
        onClick={onClose}
      />
      <motion.div
        ref={panel}
        role="dialog"
        aria-modal="true"
        aria-label={story.title}
        tabIndex={-1}
        initial={{ x: "100%" }}
        animate={{ x: 0 }}
        exit={{ x: "100%" }}
        transition={{
          duration: reduceMotion ? 0 : 0.35,
          ease: [0.32, 0.72, 0, 1],
        }}
        className="absolute inset-y-0 right-0 flex w-full max-w-[760px] flex-col border-l border-rule bg-card shadow-2xl outline-none"
      >
        <header className="flex items-center gap-3 border-b-2 border-ink px-5 py-3 md:px-10">
          <span className="kicker text-[10px] text-brand">{story.sources.map((s) => s.source).join(" · ")}</span>
          <span className="font-mono text-[10px] text-muted-foreground">{ago(story.publishedAt)}</span>
          {translated && <span className="kicker border border-rule px-1 text-[10px] text-muted-foreground normal-case">çeviri</span>}
          <a
            href={story.url}
            target="_blank"
            rel="noreferrer"
            className="ml-auto inline-flex items-center gap-1 text-xs text-muted-foreground hover:text-foreground hover:underline"
          >
            Kaynakta aç <ExternalLink className="size-3" />
          </a>
          <button
            type="button"
            onClick={onClose}
            aria-label="Kapat"
            className="-mr-2 rounded p-1.5 text-muted-foreground hover:bg-muted hover:text-foreground"
          >
            <X className="size-5" />
          </button>
        </header>

        <div className="flex-1 overflow-y-auto px-5 pt-8 pb-16 md:px-10">
          <h1 className="headline text-3xl leading-tight tracking-tight md:text-4xl">{story.title}</h1>
          {story.originalTitle && <p className="mt-2 text-sm text-muted-foreground italic">{story.originalTitle}</p>}
          {article.byline && <p className="kicker mt-3 text-[10px] text-muted-foreground">{article.byline}</p>}

          {image && <ReaderPhoto src={image} />}

          {isLoading ? (
            <Loading foreign={!!story.originalTitle} />
          ) : isError || !data?.complete ? (
            <Unavailable story={story} />
          ) : (
            <>
              {data.needsTranslation && !data.translated && <Notice>Çeviri sunucusu kapalı; haberin özgün metni gösteriliyor.</Notice>}
              <Body article={data} />
            </>
          )}

          {data?.complete && (
            <footer className="mt-12 border-t border-rule pt-3 text-xs text-muted-foreground">
              Metin {story.sources[0]?.source ?? "kaynağın"} sitesinden alınmıştır
              {data.translated ? " ve bilgisayarında makine çevirisiyle Türkçeye çevrilmiştir; hatalar olabilir" : ""}.{" "}
              <a href={story.url} target="_blank" rel="noreferrer" className="underline underline-offset-2 hover:text-foreground">
                Haberin aslı
              </a>
            </footer>
          )}
        </div>
      </motion.div>
    </div>
  )
}

function Body({ article }: { article: ArticleView }) {
  return (
    <div className="mt-6 space-y-4 text-[17px] leading-[1.7]">
      {article.blocks.map((block, i) => {
        switch (block.kind) {
          case "h":
            return (
              <h2 key={i} className="headline pt-3 text-xl">
                {block.text}
              </h2>
            )
          case "quote":
            return (
              <blockquote key={i} className="border-l-2 border-brand pl-4 text-muted-foreground italic">
                {block.text}
              </blockquote>
            )
          case "li":
            return (
              <p key={i} className="relative pl-5 before:absolute before:left-1 before:content-['•']">
                {block.text}
              </p>
            )
          default:
            return (
              <p
                key={i}
                className={cn(
                  i === 0 &&
                    "first-letter:headline first-letter:float-left first-letter:mr-2 first-letter:text-5xl first-letter:leading-[0.85]",
                )}
              >
                {block.text}
              </p>
            )
        }
      })}
    </div>
  )
}

function Loading({ foreign }: { foreign: boolean }) {
  return (
    <div className="mt-6 space-y-3">
      <p className="text-sm text-muted-foreground">
        {foreign ? "Haber getiriliyor ve Türkçeye çevriliyor; uzun haberlerde birkaç saniye sürebilir…" : "Haber getiriliyor…"}
      </p>
      {Array.from({ length: 9 }, (_, i) => (
        <Skeleton key={i} className={cn("h-4", i % 4 === 3 ? "w-2/3" : "w-full")} />
      ))}
    </div>
  )
}

function Unavailable({ story }: { story: Story }) {
  return (
    <div className="mt-6">
      {story.summary && <p className="text-[17px] leading-[1.7]">{story.summary}</p>}
      <Notice>
        Bu haberin tamamı burada açılamadı (abonelik gerektiren, video ya da galeri sayfası olabilir).{" "}
        <a href={story.url} target="_blank" rel="noreferrer" className="font-medium text-foreground underline underline-offset-2">
          Kaynakta oku
        </a>
      </Notice>
    </div>
  )
}

function Notice({ children }: { children: ReactNode }) {
  return <p className="mt-6 border-y border-rule py-2 text-sm text-muted-foreground">{children}</p>
}

function ReaderPhoto({ src }: { src: string }) {
  const [failed, setFailed] = useState(false)
  if (failed) return null
  return (
    <img
      src={src}
      alt=""
      referrerPolicy="no-referrer"
      onError={() => setFailed(true)}
      className="mt-6 aspect-[16/9] w-full bg-muted object-cover"
    />
  )
}

const ago = (iso: string) => formatDistanceToNowStrict(parseISO(iso), { locale: tr, addSuffix: true })
