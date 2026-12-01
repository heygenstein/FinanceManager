import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { api } from "./api"
import type { CreateTransaction, Transaction } from "./types"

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
