using FinanceManager.Application.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FinanceManager.Api;

// İş kuralı ihlallerini 400 Bad Request + ProblemDetails'e çevirir.
// Böylece endpoint'lerde tek tek try/catch yazmayız; arayüz "detail" alanını kullanıcıya gösterir.
// Diğer (beklenmeyen) hatalar bu handler'dan geçer, varsayılan 500 yanıtına düşer ve loglanır.
public class BusinessRuleExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BusinessRuleException)
            return false;

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "İş kuralı ihlali",
                Detail = exception.Message
            }
        });
    }
}
