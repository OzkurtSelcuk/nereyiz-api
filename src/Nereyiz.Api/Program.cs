using Microsoft.EntityFrameworkCore;
using Nereyiz.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

// Saat: kod "şu an"ı DateTime.UtcNow yerine buradan okur.
// Testler bunu sahte bir saatle değiştirip zamanı ileri sarabilir.
builder.Services.AddSingleton(TimeProvider.System);

// Veritabanı: bağlantı bilgisi appsettings dosyasındaki "Default" ayarından okunur.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// Testlerin uygulamayı başlatabilmesi için Program sınıfını dışarıya açıyoruz.
public partial class Program { }
