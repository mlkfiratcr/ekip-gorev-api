using EkipGorev.Api.Data;
using EkipGorev.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace EkipGorev.Api.Infrastructure;

// İsteği yapan kullanıcıyı X-User-Id başlığından bulur. Kullanıcı yoksa istek controller'a ulaşmaz.
public class CurrentUserMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-User-Id";
    private const string ItemKey = "CurrentUser";

    public async Task InvokeAsync(HttpContext context, AppDbContext db)
    {
        if (!int.TryParse(context.Request.Headers[HeaderName], out var userId))
            throw AppException.Unauthorized($"{HeaderName} başlığında geçerli bir kullanıcı Id'si gönderilmelidir.");

        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw AppException.Unauthorized($"{userId} Id'li kullanıcı bulunamadı.");

        context.Items[ItemKey] = user;
        await next(context);
    }

    public static User GetCurrentUser(HttpContext context) => (User)context.Items[ItemKey]!;
}
