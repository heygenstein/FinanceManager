import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { api } from "./api"
import type { Story, ChartRange, CreateAlertRule, CreateTransaction, DisclosureScope, Transaction, WatchlistEntry } from "./types"

// TanStack Query: sunucu verisini önbellekler, arka planda tazeler, yükleniyor/hata durumlarını yönetir.
// Bir kayıt değişince ilgili sorguları "geçersiz" sayarız (invalidate); ekranlar kendiliğinden yenilenir.

export const keys = {
  overview: ["overview"] as const,
  transactions: ["transactions"] as const,
  categories: ["categories"] as const,
  market: ["market"] as const,
}

export const useOverview = () => useQuery({ queryKey: keys.overview, queryFn: api.overview })

export const useTransactions = () => useQuery({ queryKey: keys.transactions, queryFn: api.transactions })

export const useCategories = () =>
  useQuery({ queryKey: keys.categories, queryFn: api.categories, staleTime: Infinity })

export const useMarket = () =>
  useQuery({
    queryKey: keys.market,
    queryFn: api.marketOverview,
    refetchInterval: 60_000, // her dakika tazele (API de 60 sn önbellekliyor)
    refetchIntervalInBackground: false,
  })

function useInvalidatePersonalFinance() {
  const client = useQueryClient()
  return () =>
    Promise.all([
      client.invalidateQueries({ queryKey: keys.overview }),
      client.invalidateQueries({ queryKey: keys.transactions }),
    ])
}

export function useCreateTransaction() {
  const invalidate = useInvalidatePersonalFinance()
  return useMutation({
    mutationFn: (body: CreateTransaction) => api.createTransaction(body),
    onSuccess: invalidate,
  })
}

export function useDeleteTransaction() {
  const invalidate = useInvalidatePersonalFinance()
  const create = useCreateTransaction()

  return useMutation({
    mutationFn: (transaction: Transaction) => api.deleteTransaction(transaction.id),
    onSuccess: async (_, transaction) => {
      await invalidate()
      // "Geri al": silinen kaydı aynı bilgilerle yeniden oluşturur.
      toast(`“${transaction.description}” silindi`, {
        action: {
          label: "Geri al",
          onClick: () =>
            create.mutate(
              {
                amount: transaction.amount,
                type: transaction.type,
                date: transaction.date,
                description: transaction.description,
                categoryId: transaction.categoryId,
              },
              { onSuccess: () => toast.success("İşlem geri alındı") },
            ),
        },
      })
    },
    onError: (error) => toast.error(error.message),
  })
}

export function useSampleData() {
  const invalidate = useInvalidatePersonalFinance()

  const load = useMutation({
    mutationFn: api.createSampleData,
    onSuccess: async (result) => {
      await invalidate()
      toast.success("Örnek veriler yüklendi", { description: `${result.created} işlem eklendi (son 6 ay).` })
    },
    onError: (error) => toast.error(error.message),
  })

  const clear = useMutation({
    mutationFn: api.clearSampleData,
    onSuccess: async (result) => {
      await invalidate()
      toast.success("Örnek veriler temizlendi", { description: `${result.deleted} işlem silindi. Gerçek kayıtlarınız duruyor.` })
    },
    onError: (error) => toast.error(error.message),
  })

  return { load, clear }
}

// --- Piyasalar ---

export const marketKeys = {
  watchlist: ["watchlist"] as const,
  history: (symbol: string, range: ChartRange) => ["history", symbol, range] as const,
  search: (q: string) => ["search", q] as const,
  tcmb: ["tcmb"] as const,
  dataSources: ["data-sources"] as const,
}

export const useWatchlist = () =>
  useQuery({ queryKey: marketKeys.watchlist, queryFn: api.watchlist, refetchInterval: 60_000 })

export const usePriceHistory = (symbol: string | null, range: ChartRange) =>
  useQuery({
    queryKey: marketKeys.history(symbol ?? "", range),
    queryFn: () => api.priceHistory(symbol!, range),
    enabled: !!symbol,
    staleTime: 5 * 60_000,
    placeholderData: (previous) => previous, // aralık değişirken eski grafik kaybolmasın
  })

export const useInstrumentSearch = (q: string) =>
  useQuery({
    queryKey: marketKeys.search(q),
    queryFn: () => api.searchInstruments(q),
    enabled: q.trim().length >= 2,
    staleTime: 10 * 60_000,
  })

export const useTcmb = () => useQuery({ queryKey: marketKeys.tcmb, queryFn: api.tcmb, staleTime: 10 * 60_000 })

export const useDataSources = () =>
  useQuery({ queryKey: marketKeys.dataSources, queryFn: api.dataSources, refetchInterval: 30_000 })

export function useAddToWatchlist() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (symbol: string) => api.addToWatchlist(symbol),
    onSuccess: () => client.invalidateQueries({ queryKey: marketKeys.watchlist }),
  })
}

export function useRemoveFromWatchlist() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (entry: WatchlistEntry) => api.removeFromWatchlist(entry.instrumentId),
    onSuccess: async (_, entry) => {
      await client.invalidateQueries({ queryKey: marketKeys.watchlist })
      toast(`${entry.name} takip listesinden çıkarıldı`)
    },
    onError: (error) => toast.error(error.message),
  })
}

export function useRefreshDataSource() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (source: string) => api.refreshDataSource(source),
    onSuccess: () => {
      toast.success("Güncelleme sıraya alındı", { description: "Arka planda çalışıyor; birkaç saniye içinde yansır." })
      // İş arka planda; kısa bir süre sonra durumları ve verileri tazele.
      setTimeout(() => {
        client.invalidateQueries({ queryKey: marketKeys.dataSources })
        client.invalidateQueries({ queryKey: marketKeys.tcmb })
        client.invalidateQueries({ queryKey: marketKeys.watchlist })
      }, 4000)
    },
    onError: (error) => toast.error(error.message),
  })
}

// --- KAP ve haberler ---

export const useDisclosures = (scope: DisclosureScope, days: number) =>
  useQuery({
    queryKey: ["disclosures", scope, days],
    queryFn: () => api.disclosures(scope, days),
    refetchInterval: 2 * 60_000,
    placeholderData: (previous) => previous,
  })

export const useNews = (limit = 60) =>
  useQuery({ queryKey: ["news", limit], queryFn: () => api.news(limit), refetchInterval: 5 * 60_000 })

// --- Halka arz ---

export const useIpoBoard = () => useQuery({ queryKey: ["ipo"], queryFn: api.ipo, staleTime: 5 * 60_000 })

// --- Alarmlar ve bildirimler ---

const alertKeys = { rules: ["alerts"] as const, notifications: ["notifications"] as const, unread: ["unread"] as const, channels: ["channels"] as const }

export const useAlertRules = () => useQuery({ queryKey: alertKeys.rules, queryFn: api.alerts })
export const useNotifications = () =>
  useQuery({ queryKey: alertKeys.notifications, queryFn: () => api.notifications(60), refetchInterval: 60_000 })
export const useUnreadCount = () => useQuery({ queryKey: alertKeys.unread, queryFn: api.unreadCount, refetchInterval: 60_000 })
export const useChannels = () => useQuery({ queryKey: alertKeys.channels, queryFn: api.channels, staleTime: 5 * 60_000 })

function useInvalidateAlerts() {
  const client = useQueryClient()
  return () => Promise.all(Object.values(alertKeys).map((queryKey) => client.invalidateQueries({ queryKey })))
}

export function useCreateAlert() {
  const invalidate = useInvalidateAlerts()
  return useMutation({ mutationFn: (body: CreateAlertRule) => api.createAlert(body), onSuccess: invalidate })
}

export function useAlertActions() {
  const invalidate = useInvalidateAlerts()
  const onError = (error: Error) => toast.error(error.message)
  return {
    toggle: useMutation({ mutationFn: (r: { id: number; isActive: boolean }) => api.setAlertActive(r.id, r.isActive), onSuccess: invalidate, onError }),
    remove: useMutation({
      mutationFn: (id: number) => api.deleteAlert(id),
      onSuccess: async () => { await invalidate(); toast("Alarm silindi") },
      onError,
    }),
    evaluate: useMutation({
      mutationFn: api.evaluateAlerts,
      onSuccess: async (r) => { await invalidate(); toast(r.created > 0 ? `${r.created} yeni bildirim` : "Kontrol edildi, yeni bildirim yok") },
      onError,
    }),
    summary: useMutation({
      mutationFn: api.sendMorningSummary,
      onSuccess: async (r) => { await invalidate(); toast(r.created ? "Sabah özeti hazırlandı" : "Bugünün özeti zaten hazırlanmış") },
      onError,
    }),
    test: useMutation({ mutationFn: api.testChannel, onSuccess: () => toast.success("Deneme mesajı Telegram'a gönderildi"), onError }),
    readAll: useMutation({ mutationFn: api.markAllRead, onSuccess: invalidate, onError }),
  }
}

// --- E-posta bülteni ---

const newsletterKeys = { status: ["newsletter-status"] as const, issues: ["newsletter-issues"] as const, subscribers: ["subscribers"] as const }

export const useNewsletterStatus = () => useQuery({ queryKey: newsletterKeys.status, queryFn: api.newsletterStatus })
export const useNewsletterIssues = () => useQuery({ queryKey: newsletterKeys.issues, queryFn: api.newsletterIssues })
export const useSubscribers = () => useQuery({ queryKey: newsletterKeys.subscribers, queryFn: api.subscribers })

export function useNewsletterActions() {
  const client = useQueryClient()
  const invalidate = () => Promise.all(Object.values(newsletterKeys).map((queryKey) => client.invalidateQueries({ queryKey })))
  const onError = (error: Error) => toast.error(error.message)
  return {
    add: useMutation({ mutationFn: (s: { email: string; name: string }) => api.addSubscriber(s.email, s.name), onSuccess: invalidate }),
    toggle: useMutation({ mutationFn: (s: { id: number; isActive: boolean }) => api.setSubscriberActive(s.id, s.isActive), onSuccess: invalidate, onError }),
    remove: useMutation({ mutationFn: (id: number) => api.removeSubscriber(id), onSuccess: invalidate, onError }),
    test: useMutation({
      mutationFn: api.sendNewsletterTest,
      onSuccess: () => toast.success("Deneme bülteni kendi adresine gönderildi", { description: "Gelen kutunu (ve spam klasörünü) kontrol et." }),
      onError,
    }),
    sendNow: useMutation({
      mutationFn: api.sendNewsletterNow,
      onSuccess: async (r) => {
        await invalidate()
        toast(r.sent > 0 ? `Bülten ${r.sent} kişiye gönderildi` : "Gönderilmedi: bugünün sayısı zaten gitmiş ya da aktif abone yok")
      },
      onError,
    }),
  }
}

// --- Gazete ---

// Haberler 15 dakikada bir yenilenir; gazete de o sıklıkta tazelenir.
// Haberin tamamı: sayfa kaynaktan okunup çevrildiği için ilk açılış birkaç saniye sürebilir; sonra bellekte.
export const useArticle = (story: Story) =>
  useQuery({
    queryKey: ["article", story.url],
    queryFn: () => api.article([story.url, ...story.sources.map((s) => s.url)]),
    staleTime: Infinity,
    retry: false,
  })

export const useNewspaper = () => useQuery({ queryKey: ["newspaper"], queryFn: api.newspaper, staleTime: 5 * 60_000, refetchInterval: 15 * 60_000 })
