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
    // Veritabanı yoksa tabloları ve dört kullanıcıyı oluşturur.
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseMiddleware<CurrentUserMiddleware>();
app.MapControllers();

await app.RunAsync();
