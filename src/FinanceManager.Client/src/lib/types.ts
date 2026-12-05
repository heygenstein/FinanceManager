// C# API'nin döndürdüğü JSON şekilleri (DTO'lar). Alan adları camelCase gelir.

export type TransactionType = "Income" | "Expense"

export interface Category {
  id: number
  name: string
  type: TransactionType
}

export interface Transaction {
  id: number
  amount: number
  type: TransactionType
  date: string // "2026-12-01" (DateOnly)
  description: string
  categoryId: number
  categoryName: string
  isSample: boolean
}

export interface CreateTransaction {
  amount: number
  type: TransactionType
  date: string
  description: string
  categoryId: number
}

export interface PeriodTotals {
  income: number
  expense: number
  net: number
}

export interface MonthlyTotals extends PeriodTotals {
  year: number
  month: number
}

export interface CategoryTotal {
  categoryId: number
  categoryName: string
  total: number
}

export interface SpendingCurvePoint {
  day: number
  current: number | null
  previous: number | null
}

export interface Overview {
  currentMonth: PeriodTotals
  previousMonth: PeriodTotals
  lastTwelveMonths: MonthlyTotals[]
  expenseByCategory: CategoryTotal[]
  spendingCurve: SpendingCurvePoint[]
  savingsRate: number
  hasTransactions: boolean
  hasSampleData: boolean
}

export type MarketAssetClass = "Index" | "Currency" | "Commodity" | "Crypto" | "Equity" | "Fund"

export interface MarketQuote {
  symbol: string
  name: string
  assetClass: MarketAssetClass
  price: number
  previousClose: number
  change: number
  changePercent: number
  currency: string
  asOf: string
  source: string
  isDelayed: boolean
  sparkline: number[]
}

export type ChartRange = "1M" | "3M" | "6M" | "1Y" | "5Y"

export interface InstrumentInfo {
  symbol: string
  name: string
  assetClass: MarketAssetClass
  currency: string
  exchange: string
}

export interface WatchlistEntry {
  instrumentId: number
  symbol: string
  name: string
  assetClass: MarketAssetClass
  currency: string
  quote: MarketQuote | null
  week52High: number | null
  week52Low: number | null
  lastHistoryDate: string | null
}

export interface PriceHistoryView {
  symbol: string
  name: string
  currency: string
  assetClass: MarketAssetClass
  points: { date: string; close: number }[]
  high: number | null
  low: number | null
  changePercent: number | null
}

export interface TcmbRateView {
  currencyCode: string
  name: string
  unit: number
  forexBuying: number | null
  forexSelling: number | null
  banknoteBuying: number | null
  banknoteSelling: number | null
  changePercent: number | null
}

export interface TcmbView {
  date: string
  bulletinNo: string
  previousDate: string | null
  rates: TcmbRateView[]
}

export interface DataSourceStatus {
  source: string
  title: string
  description: string
  lastSuccessAt: string | null
  lastRunAt: string | null
  lastRunSucceeded: boolean
  lastError: string | null
  lastItemCount: number
  isStale: boolean
}

export type DisclosureScope = "watchlist" | "important" | "all"
export type DisclosureImportance = "Noise" | "Normal" | "Important"

export interface DisclosureView {
  id: number
  publishedAt: string
  company: string
  stockCodes: string[]
  subject: string
  summary: string | null
  importance: DisclosureImportance
  url: string
  isWatchlisted: boolean
}

export interface NewsView {
  id: number
  source: string
  title: string
  url: string
  publishedAt: string
}

export type IpoStatus = "InReview" | "Approved" | "LeftTheList"

export interface IpoApplicationView {
  id: number
  company: string
  appliedOn: string
  daysInReview: number
  status: IpoStatus
  firstSeenAt: string
  removedAt: string | null
  approvalBulletinNo: string | null
  approvedOn: string | null
  approvalBulletinUrl: string | null
}

export interface SpkBulletin {
  no: string
  date: string
  url: string
  processedAt: string
  hasShareIssues: boolean
}

export interface IpoBoard {
  approved: IpoApplicationView[]
  inReview: IpoApplicationView[]
  leftTheList: IpoApplicationView[]
  kapActivity: DisclosureView[]
  recentBulletins: SpkBulletin[]
}

export type AlertType = "PriceAbove" | "PriceBelow" | "DailyMoveAbove" | "WatchlistDisclosure" | "IpoApproved" | "IpoApplication"

export interface AlertRuleView {
  id: number
  type: AlertType
  symbol: string | null
  instrumentName: string | null
  threshold: number | null
  isActive: boolean
  createdAt: string
  lastTriggeredAt: string | null
  description: string
}

export interface CreateAlertRule {
  type: AlertType
  symbol?: string | null
  threshold?: number | null
}

export type NotificationKind = "Alert" | "MorningSummary" | "System"

export interface NotificationView {
  id: number
  kind: NotificationKind
  title: string
  body: string
  url: string | null
  createdAt: string
  isRead: boolean
  sentToTelegram: boolean
}

export interface ChannelStatus {
  name: string
  isConfigured: boolean
}

export interface SubscriberView {
  id: number
  email: string
  name: string | null
  isActive: boolean
  createdAt: string
}

export interface NewsletterIssue {
  date: string
  issueNumber: number
  subject: string
  startedAt: string
  finishedAt: string | null
  sentCount: number
  failedCount: number
}

export interface NewsletterStatus {
  emailConfigured: boolean
  fromAddress: string | null
  activeSubscribers: number
  sendAt: string
  today: NewsletterIssue | null
}

// --- Gazete ---

export type NewsSection = "Economy" | "Agenda" | "Sports" | "Magazine" | "Technology" | "WorldEconomy" | "Deals"

export interface StorySource {
  source: string
  url: string
}

export interface Story {
  title: string
  summary: string | null
  imageUrl: string | null
  section: NewsSection
  publishedAt: string
  url: string
  sources: StorySource[]
  sourceCount: number
  originalTitle: string | null
}

export type PageSection = "front" | "technology" | "economy" | "sports" | "deals" | "agenda" | "magazine"

export interface NewspaperPage {
  number: number
  section: PageSection
  title: string
  lead: Story | null
  stories: Story[]
  briefs: Story[]
  showMarkets: boolean
  showRates: boolean
  showKap: boolean
  showIpo: boolean
}

export interface IpoSnapshot {
  inReview: number
  newApplications: string[]
  approvals: string[]
}

export interface ArticleBlock {
  kind: "p" | "h" | "li" | "quote"
  text: string
}

// Haberin tamamı (gazetedeki okuma paneli)
export interface ArticleView {
  url: string
  source: string
  title: string
  originalTitle: string | null
  summary: string | null
  publishedAt: string
  imageUrl: string | null
  byline: string | null
  blocks: ArticleBlock[]
  complete: boolean
  translated: boolean
  needsTranslation: boolean
}

export interface NewspaperEdition {
  date: string
  issueNumber: number
  generatedAt: string
  marketHeadline: string
  marketParagraph: string | null
  quotes: MarketQuote[]
  rates: TcmbView | null
  kap: DisclosureView[]
  ipo: IpoSnapshot
  pages: NewspaperPage[]
}
