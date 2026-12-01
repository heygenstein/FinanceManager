using FinanceManager.Application.PersonalFinance;
using FinanceManager.Domain.PersonalFinance;

namespace FinanceManager.Api.Endpoints;

// Minimal API: her endpoint bir satırlık eşleme + küçük bir metot.
// Servisler parametre olarak DI'dan gelir (TransactionService service gibi).
public static class PersonalFinanceEndpoints
{
    public static RouteGroupBuilder MapPersonalFinanceEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/overview", (OverviewService service, CancellationToken ct) => service.GetAsync(ct));

        api.MapGet("/categories", async (TransactionType? type, CategoryService service, CancellationToken ct) =>
        {
            var expense = await service.GetByTypeAsync(TransactionType.Expense, ct);
            var income = await service.GetByTypeAsync(TransactionType.Income, ct);
            var all = type switch
            {
                TransactionType.Expense => expense,
                TransactionType.Income => income,
                _ => income.Concat(expense).ToList()
            };
            return all.Select(c => new CategoryDto(c.Id, c.Name, c.Type));
        });

        var transactions = api.MapGroup("/transactions");

        transactions.MapGet("/", async (TransactionService service, CancellationToken ct) =>
            (await service.GetAllAsync(ct)).Select(TransactionDto.From));

        transactions.MapPost("/", async (CreateTransactionRequest request, TransactionService service, CancellationToken ct) =>
        {
            var transaction = new Transaction
            {
                Amount = request.Amount,
                Type = request.Type,
                Date = request.Date,
                Description = request.Description ?? string.Empty,
                CategoryId = request.CategoryId
            };
            await service.AddAsync(transaction, ct);   // kural ihlali -> BusinessRuleExceptionHandler -> 400
            return TypedResults.Created($"/api/transactions/{transaction.Id}", new { transaction.Id });
        });

        transactions.MapDelete("/{id:int}", async (int id, TransactionService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(id, ct);
            return TypedResults.NoContent();
        });

        var samples = api.MapGroup("/sample-data");
        samples.MapPost("/", async (SampleDataService service, CancellationToken ct) =>
            new { Created = await service.GenerateAsync(ct) });
        samples.MapDelete("/", async (SampleDataService service, CancellationToken ct) =>
            new { Deleted = await service.ClearAsync(ct) });

        return api;
    }
}

// API'nin dışarıya verdiği şekiller (DTO). Entity'leri doğrudan döndürmüyoruz:
// veritabanı modeli değişse bile API sözleşmesi sabit kalsın.
public record CategoryDto(int Id, string Name, TransactionType Type);

public record CreateTransactionRequest(decimal Amount, TransactionType Type, DateOnly Date, string? Description, int CategoryId);

public record TransactionDto(
    int Id, decimal Amount, TransactionType Type, DateOnly Date, string Description,
    int CategoryId, string CategoryName, bool IsSample)
{
    public static TransactionDto From(Transaction t) =>
        new(t.Id, t.Amount, t.Type, t.Date, t.Description, t.CategoryId, t.Category?.Name ?? "", t.IsSample);
}
