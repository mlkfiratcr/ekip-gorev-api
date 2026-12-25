using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EkipGorev.Api.Infrastructure;

public class AppExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        // Beklenmeyen hataların ayrıntısı dışarı verilmez; onları varsayılan işleyici 500 olarak döner.
        if (exception is not AppException appException)
            return false;

        context.Response.StatusCode = appException.StatusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = appException.StatusCode,
                Detail = appException.Message
            }
        });
    }
}
