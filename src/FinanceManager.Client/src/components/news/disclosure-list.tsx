import { format, parseISO } from "date-fns"
import { ArrowUpRight } from "lucide-react"
import { formatDayHeading } from "@/lib/format"
import type { DisclosureView } from "@/lib/types"
import { cn } from "@/lib/utils"

// KAP bildirim akışı, güne göre gruplu. Takip listesindeki şirketler solda mürekkep çizgisiyle işaretlenir.
export function DisclosureList({ items, compact = false }: { items: DisclosureView[]; compact?: boolean }) {
  if (items.length === 0)
    return <p className="deck py-6 text-center text-muted-foreground">Bu kapsamda bildirim yok.</p>

  if (compact) return <div className="divide-y divide-rule">{items.map((d) => <DisclosureRow key={d.id} item={d} compact />)}</div>

  const groups = new Map<string, DisclosureView[]>()
  for (const d of items) {
    const day = format(parseISO(d.publishedAt), "yyyy-MM-dd")
    groups.set(day, [...(groups.get(day) ?? []), d])
  }

  return (
    <div className="space-y-6">
      {[...groups.entries()].map(([day, list]) => (
        <section key={day}>
          <div className="kicker flex items-baseline justify-between border-b border-ink pb-1">
            {formatDayHeading(day)}
            <span className="normal-case tracking-normal text-muted-foreground">{list.length} bildirim</span>
          </div>
          <div className="divide-y divide-rule">
            {list.map((d) => <DisclosureRow key={d.id} item={d} />)}
          </div>
        </section>
      ))}
    </div>
  )
}

function DisclosureRow({ item: d, compact }: { item: DisclosureView; compact?: boolean }) {
  return (
    <a
      href={d.url}
      target="_blank"
      rel="noreferrer"
      className={cn(
        "group grid grid-cols-[3rem_1fr] gap-x-3 py-2.5 transition-colors hover:bg-accent/50",
        d.isWatchlisted && "shadow-[inset_3px_0_0_0_var(--ink)] pl-2",
      )}
    >
      <time className="pt-0.5 font-mono text-xs text-muted-foreground tabular">{format(parseISO(d.publishedAt), "HH:mm")}</time>
      <div className="min-w-0">
        <div className="flex flex-wrap items-baseline gap-x-2">
          {d.stockCodes.length > 0 && <span className="font-mono text-xs font-semibold">{d.stockCodes.join(" · ")}</span>}
          <span className={cn("truncate text-sm", compact && "max-w-[14rem]")}>{d.company}</span>
          {d.importance === "Important" && <span className="kicker text-[9px] text-negative">önemli</span>}
          {d.isWatchlisted && <span className="kicker text-[9px] text-brand">takipte</span>}
          <ArrowUpRight className="ml-auto size-3.5 shrink-0 text-muted-foreground opacity-0 group-hover:opacity-100" />
        </div>
        <div className="headline mt-0.5 text-[15px] leading-snug font-medium">{d.subject}</div>
        {d.summary && !compact && <p className="mt-0.5 line-clamp-2 text-sm text-muted-foreground">{d.summary}</p>}
      </div>
    </a>
  )
}
