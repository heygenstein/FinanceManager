import { NavLink } from "react-router"
import { Badge } from "@/components/ui/badge"
import { cn } from "@/lib/utils"
import { navSections } from "./nav"

export function Logo({ className }: { className?: string }) {
  return (
    <div className={cn("flex items-center gap-2.5", className)}>
      <div className="relative grid size-8 place-items-center rounded-lg bg-gradient-to-br from-brand to-chart-6 shadow-[0_0_24px_-4px_var(--brand)]">
        <svg viewBox="0 0 24 24" className="size-4.5 text-white" fill="none" stroke="currentColor" strokeWidth={2.4} strokeLinecap="round" strokeLinejoin="round" aria-hidden>
          <path d="M3 17l5-5 4 4 8-9" />
          <path d="M15 7h5v5" />
        </svg>
      </div>
      <div className="leading-tight">
        <div className="text-[15px] font-semibold tracking-tight">FinanceManager</div>
        <div className="text-[11px] text-muted-foreground">Kişisel finans terminali</div>
      </div>
    </div>
  )
}

export function SidebarNav({ onNavigate }: { onNavigate?: () => void }) {
  return (
    <nav className="flex flex-col gap-6">
      {navSections.map((section) => (
        <div key={section.title}>
          <div className="mb-1.5 px-2.5 text-[11px] font-medium tracking-wider text-muted-foreground/80 uppercase">
            {section.title}
          </div>
          <ul className="flex flex-col gap-0.5">
            {section.items.map((item) =>
              item.phase ? (
                <li key={item.title}>
                  <div className="flex cursor-not-allowed items-center gap-2.5 rounded-lg px-2.5 py-2 text-sm text-muted-foreground/60">
                    <item.icon className="size-4" />
                    <span className="flex-1">{item.title}</span>
                    <Badge variant="outline" className="h-5 px-1.5 text-[10px] font-normal text-muted-foreground/70">
                      {item.phase}
                    </Badge>
                  </div>
                </li>
              ) : (
                <li key={item.title}>
                  <NavLink
                    to={item.href}
                    end
                    onClick={onNavigate}
                    className={({ isActive }) =>
                      cn(
                        "relative flex items-center gap-2.5 rounded-lg px-2.5 py-2 text-sm transition-colors",
                        isActive
                          ? "bg-sidebar-accent font-medium text-sidebar-accent-foreground before:absolute before:inset-y-2 before:-left-3 before:w-0.5 before:rounded-full before:bg-brand"
                          : "text-sidebar-foreground/75 hover:bg-sidebar-accent/60 hover:text-sidebar-foreground",
                      )
                    }
                  >
                    <item.icon className="size-4" />
                    {item.title}
                  </NavLink>
                </li>
              ),
            )}
          </ul>
        </div>
      ))}
    </nav>
  )
}
