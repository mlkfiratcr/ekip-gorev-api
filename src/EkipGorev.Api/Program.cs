using System.Text.Json.Serialization;
using EkipGorev.Api.Data;
using EkipGorev.Api.Infrastructure;
using EkipGorev.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<WorkloadReportService>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AppExceptionHandler>();

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));

        // Örneğin güncelleme isteğine "status" yazılırsa sessizce yok saymak yerine 400 döner.
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    })
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = context =>
        {
            var problem = new ValidationProblemDetails(context.ModelState)
            {
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = "İstekteki alanlar geçersiz. Ayrıntılar errors alanındadır."
            };
            return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
        });

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // Veritabanı yoksa tabloları ve dört kullanıcıyı oluşturur.
    await db.Database.EnsureCreatedAsync();

    // "dotnet run ... -- seed 10000" örnek veriyi ekler ve API'yi başlatmadan çıkar.
    if (args is ["seed", var countText])
    {
        if (!int.TryParse(countText, out var taskCount) || taskCount < 1)
        {
            Console.Error.WriteLine("Görev sayısı pozitif bir tam sayı olmalıdır. Örnek: seed 10000");
            return 1;
        }

        await SampleDataGenerator.GenerateAsync(db, taskCount, DateTime.UtcNow);
        Console.WriteLine($"{taskCount} örnek görev eklendi.");
        return 0;
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseMiddleware<CurrentUserMiddleware>();
app.MapControllers();

await app.RunAsync();
return 0;
