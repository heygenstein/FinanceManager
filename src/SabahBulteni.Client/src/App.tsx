import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { ThemeProvider } from "next-themes"
import { BrowserRouter, Navigate, Route, Routes, useLocation } from "react-router"
import { AppActionsProvider } from "@/components/layout/app-actions"
import { AppShell } from "@/components/layout/app-shell"
import { Toaster } from "@/components/ui/sonner"
import { TooltipProvider } from "@/components/ui/tooltip"
import { AlertsPage } from "@/pages/alerts-page"
import { DashboardPage } from "@/pages/dashboard-page"
import { IpoPage } from "@/pages/ipo-page"
import { MarketsPage } from "@/pages/markets-page"
import { NewsPage } from "@/pages/news-page"
import { NewsletterPage } from "@/pages/newsletter-page"
import { NewspaperPage } from "@/pages/newspaper-page"
import { TransactionsPage } from "@/pages/transactions-page"

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      retry: 1,
      refetchOnWindowFocus: true, // sabah sekmeye dönünce veriler tazelensin
    },
  },
})

// Gazete eskiden /gazete adresindeydi; yer imleri ve "?sayfa=8" gibi bağlantılar çalışmaya devam etsin.
function OldNewspaperAddress() {
  const { search } = useLocation()
  return <Navigate to={{ pathname: "/", search }} replace />
}

export default function App() {
  return (
    <ThemeProvider attribute="class" defaultTheme="light" enableSystem={false} disableTransitionOnChange>
      <QueryClientProvider client={queryClient}>
        <TooltipProvider delayDuration={200}>
          <BrowserRouter>
            <AppActionsProvider>
              <Routes>
                <Route element={<AppShell />}>
                  <Route index element={<NewspaperPage />} />
                  <Route path="panel" element={<DashboardPage />} />
                  <Route path="islemler" element={<TransactionsPage />} />
                  <Route path="piyasalar" element={<MarketsPage />} />
                  <Route path="haberler" element={<NewsPage />} />
                  <Route path="halka-arz" element={<IpoPage />} />
                  <Route path="alarmlar" element={<AlertsPage />} />
                  <Route path="bulten" element={<NewsletterPage />} />
                  <Route path="gazete" element={<OldNewspaperAddress />} />
                </Route>
              </Routes>
            </AppActionsProvider>
          </BrowserRouter>
          <Toaster position="bottom-right" richColors closeButton />
        </TooltipProvider>
      </QueryClientProvider>
    </ThemeProvider>
  )
}
