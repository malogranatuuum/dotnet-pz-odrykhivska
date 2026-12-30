using FoodDelivery.DAL.Data;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

namespace FoodDelivery.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // 1. Реєстрація служб у контейнері DI
        builder.Services.AddControllers();
        builder.Services.AddOpenApi();
        builder.Services.AddProblemDetails();

        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

        var app = builder.Build();

        // 2. Налаштування конвеєра middleware (обробник помилок на початку)
        app.UseExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        app.UseHttpsRedirection();
        app.MapControllers();

        app.Run();
    }
}