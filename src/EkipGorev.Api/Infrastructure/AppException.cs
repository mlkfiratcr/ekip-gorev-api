namespace EkipGorev.Api.Infrastructure;

// Kullanıcıya nedeni açıklanarak reddedilen istekler. AppExceptionHandler bunu hata cevabına çevirir.
public class AppException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;

    public static AppException BadRequest(string message) => new(StatusCodes.Status400BadRequest, message);
    public static AppException Unauthorized(string message) => new(StatusCodes.Status401Unauthorized, message);
    public static AppException Forbidden(string message) => new(StatusCodes.Status403Forbidden, message);
    public static AppException NotFound(string message) => new(StatusCodes.Status404NotFound, message);
    public static AppException Conflict(string message) => new(StatusCodes.Status409Conflict, message);
}
