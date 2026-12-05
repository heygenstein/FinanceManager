import type {
  AlertRuleView,
  Category,
  ChannelStatus,
  CreateAlertRule,
  ChartRange,
  CreateTransaction,
  DataSourceStatus,
  DisclosureScope,
  DisclosureView,
  InstrumentInfo,
  IpoBoard,
  MarketQuote,
  NewsletterIssue,
  NewspaperEdition,
  ArticleView,
  NewsletterStatus,
  NotificationView,
  NewsView,
  Overview,
  SubscriberView,
  PriceHistoryView,
  TcmbView,
  Transaction,
  WatchlistEntry,
} from "./types"

// API'den gelen hata. C# tarafı hataları ProblemDetails olarak döndürür;
// "detail" alanı kullanıcıya gösterilecek Türkçe mesajı taşır.
export class ApiError extends Error {
  readonly status: number

  constructor(message: string, status: number) {
    super(message)
    this.status = status
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`/api${path}`, {
    ...init,
    headers: { "Content-Type": "application/json", ...init?.headers },
  })

  if (!response.ok) {
    let message = "Beklenmeyen bir hata oluştu."
    try {
      const problem = await response.json()
      if (problem?.detail) message = problem.detail
      else if (response.status >= 500) message = "Sunucuda bir hata oluştu. Ayrıntı log dosyasında."
    } catch {
      // Gövde JSON değilse varsayılan mesaj kalır.
    }
    throw new ApiError(message, response.status)
  }

  if (response.status === 204) return undefined as T
  return response.json() as Promise<T>
}

export const api = {
  overview: () => request<Overview>("/overview"),
  categories: () => request<Category[]>("/categories"),
  transactions: () => request<Transaction[]>("/transactions"),
  createTransaction: (body: CreateTransaction) =>
    request<{ id: number }>("/transactions", { method: "POST", body: JSON.stringify(body) }),
  deleteTransaction: (id: number) => request<void>(`/transactions/${id}`, { method: "DELETE" }),
  createSampleData: () => request<{ created: number }>("/sample-data", { method: "POST" }),
  clearSampleData: () => request<{ deleted: number }>("/sample-data", { method: "DELETE" }),
  marketOverview: () => request<MarketQuote[]>("/market/overview"),
  searchInstruments: (q: string) => request<InstrumentInfo[]>(`/market/search?q=${encodeURIComponent(q)}`),
  priceHistory: (symbol: string, range: ChartRange) =>
    request<PriceHistoryView>(`/market/history?symbol=${encodeURIComponent(symbol)}&range=${range}`),
  // 204 (henüz bülten yok) -> null; TanStack Query "undefined" veriyi kabul etmez.
  tcmb: async () => (await request<TcmbView | undefined>("/market/tcmb")) ?? null,
  watchlist: () => request<WatchlistEntry[]>("/watchlist"),
  addToWatchlist: (symbol: string) =>
    request<{ instrumentId: number }>("/watchlist", { method: "POST", body: JSON.stringify({ symbol }) }),
  removeFromWatchlist: (instrumentId: number) => request<void>(`/watchlist/${instrumentId}`, { method: "DELETE" }),
  dataSources: () => request<DataSourceStatus[]>("/system/data-sources"),
  disclosures: (scope: DisclosureScope, days: number) => request<DisclosureView[]>(`/disclosures?scope=${scope}&days=${days}`),
  news: (limit = 60) => request<NewsView[]>(`/news?limit=${limit}`),
  ipo: () => request<IpoBoard>("/ipo"),
  alerts: () => request<AlertRuleView[]>("/alerts"),
  createAlert: (body: CreateAlertRule) => request<{ id: number }>("/alerts", { method: "POST", body: JSON.stringify(body) }),
  setAlertActive: (id: number, isActive: boolean) =>
    request<void>(`/alerts/${id}`, { method: "PATCH", body: JSON.stringify({ isActive }) }),
  deleteAlert: (id: number) => request<void>(`/alerts/${id}`, { method: "DELETE" }),
  evaluateAlerts: () => request<{ created: number }>("/alerts/evaluate", { method: "POST" }),
  channels: () => request<ChannelStatus[]>("/alerts/channels"),
  testChannel: () => request<void>("/alerts/channels/test", { method: "POST" }),
  sendMorningSummary: () => request<{ created: boolean }>("/alerts/morning-summary", { method: "POST" }),
  notifications: (limit = 50) => request<NotificationView[]>(`/notifications?limit=${limit}`),
  unreadCount: () => request<{ count: number }>("/notifications/unread-count"),
  markAllRead: () => request<void>("/notifications/read-all", { method: "POST" }),
  newspaper: () => request<NewspaperEdition>("/newspaper"),
  // Haberin bütün kaynakları gönderilir; metni alınabilen ilk kaynak okunur.
  article: (urls: string[]) => request<ArticleView>(`/newspaper/article?${urls.map((u) => `url=${encodeURIComponent(u)}`).join("&")}`),
  newsletterStatus: () => request<NewsletterStatus>("/newsletter/status"),
  newsletterIssues: () => request<NewsletterIssue[]>("/newsletter/issues"),
  subscribers: () => request<SubscriberView[]>("/newsletter/subscribers"),
  addSubscriber: (email: string, name: string) =>
    request<{ id: number }>("/newsletter/subscribers", { method: "POST", body: JSON.stringify({ email, name }) }),
  setSubscriberActive: (id: number, isActive: boolean) =>
    request<void>(`/newsletter/subscribers/${id}`, { method: "PATCH", body: JSON.stringify({ isActive }) }),
  removeSubscriber: (id: number) => request<void>(`/newsletter/subscribers/${id}`, { method: "DELETE" }),
  sendNewsletterTest: () => request<void>("/newsletter/test", { method: "POST" }),
  sendNewsletterNow: () => request<{ sent: number }>("/newsletter/send", { method: "POST" }),
  refreshDataSource: (source: string) => request<void>(`/system/data-sources/${source}/refresh`, { method: "POST" }),
}
