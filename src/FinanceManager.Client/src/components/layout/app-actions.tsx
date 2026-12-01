import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from "react"
import type { TransactionType } from "@/lib/types"

// Uygulamanın her yerinden açılabilen ortak pencereler: komut paleti ve yeni işlem penceresi.
interface AppActions {
  commandOpen: boolean
  setCommandOpen: (open: boolean) => void
  transactionDialog: { open: boolean; type: TransactionType }
  openNewTransaction: (type?: TransactionType) => void
  closeNewTransaction: () => void
}

const AppActionsContext = createContext<AppActions | null>(null)

export function AppActionsProvider({ children }: { children: ReactNode }) {
  const [commandOpen, setCommandOpen] = useState(false)
  const [transactionDialog, setTransactionDialog] = useState<{ open: boolean; type: TransactionType }>({
    open: false,
    type: "Expense",
  })

  const openNewTransaction = useCallback((type: TransactionType = "Expense") => {
    setCommandOpen(false)
    setTransactionDialog({ open: true, type })
  }, [])
  const closeNewTransaction = useCallback(() => setTransactionDialog((s) => ({ ...s, open: false })), [])

  // Klavye kısayolları: Ctrl/⌘+K komut paleti, N yeni gider, G yeni gelir.
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if ((e.metaKey || e.ctrlKey) && e.key.toLowerCase() === "k") {
        e.preventDefault()
        setCommandOpen((open) => !open)
        return
      }
      const target = e.target as HTMLElement
      const typing = target.isContentEditable || ["INPUT", "TEXTAREA", "SELECT"].includes(target.tagName)
      if (typing || e.metaKey || e.ctrlKey || e.altKey || document.querySelector("[role=dialog]")) return
      if (e.key.toLowerCase() === "n") {
        e.preventDefault()
        openNewTransaction("Expense")
      } else if (e.key.toLowerCase() === "g") {
        e.preventDefault()
        openNewTransaction("Income")
      }
    }
    window.addEventListener("keydown", onKeyDown)
    return () => window.removeEventListener("keydown", onKeyDown)
  }, [openNewTransaction])

  const value = useMemo(
    () => ({ commandOpen, setCommandOpen, transactionDialog, openNewTransaction, closeNewTransaction }),
    [commandOpen, transactionDialog, openNewTransaction, closeNewTransaction],
  )

  return <AppActionsContext.Provider value={value}>{children}</AppActionsContext.Provider>
}

export function useAppActions() {
  const context = useContext(AppActionsContext)
  if (!context) throw new Error("useAppActions, AppActionsProvider içinde kullanılmalı")
  return context
}
