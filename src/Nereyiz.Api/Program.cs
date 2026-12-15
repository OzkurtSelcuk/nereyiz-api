using Microsoft.EntityFrameworkCore;
using Nereyiz.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// Barındırma servisleri (ör. Render) uygulamanın hangi portu dinleyeceğini PORT değişkeniyle söyler.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services.AddControllers();

// Saat: kod "şu an"ı DateTime.UtcNow yerine buradan okur.
// Testler bunu sahte bir saatle değiştirip zamanı ileri sarabilir.
builder.Services.AddSingleton(TimeProvider.System);

// Veritabanı: bağlantı bilgisi "ConnectionStrings:Default" ayarından okunur.
// Geliştirmede appsettings.Development.json'dan, canlıda ConnectionStrings__Default ortam değişkeninden gelir.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// CORS: tarayıcılar, başka bir adresteki sayfanın bu API'ye istek atmasına ancak izin verirsek izin verir.
// İzin verilen adresler appsettings.json'daki "AllowedOrigins" listesinde.
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigins)
        .WithMethods("GET", "POST")
        .WithHeaders("Content-Type")));

builder.Services.AddOpenApi();

var app = builder.Build();

// Uygulama açılırken veritabanında eksik migration varsa uygular.
// Böylece canlıya yeni bir sürüm çıkınca tablolar da kendiliğinden güncellenir.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();

app.MapControllers();

app.Run();

// Testlerin uygulamayı başlatabilmesi için Program sınıfını dışarıya açıyoruz.
public partial class Program { }
