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

export type MarketAssetClass = "Index" | "Currency" | "Commodity" | "Crypto"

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
