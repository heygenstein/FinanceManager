namespace FinanceManager.Application.Common;

// İş kuralı ihlali: kullanıcıya olduğu gibi gösterilebilecek, beklenen bir hata.
// Arayüz bu türü yakalayıp mesajı gösterir; diğer (beklenmeyen) hatalar loglanır.
public class BusinessRuleException(string message) : Exception(message);
