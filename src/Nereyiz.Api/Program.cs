using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Nereyiz.Api.Data;
using Swashbuckle.AspNetCore.SwaggerUI;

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

// OpenAPI: API'nin tüm uç noktalarını, isteklerini ve cevaplarını anlatan makine okunur belge (/openapi/v1.json).
builder.Services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
{
    document.Info = new OpenApiInfo
    {
        Title = "Nereyiz Score API",
        Version = "v1",
        Description = "Nereyiz? coğrafya oyununun skorlarını kaydeden ve sıralamaları sunan REST API. " +
                      "Bir oyun POST /runs ile başlar, POST /runs/{id}/finish ile biter; süreyi sunucu ölçer."
    };
    // Sunucu adresini belgeye yazmıyoruz: Swagger sayfası istekleri açıldığı adrese gönderir.
    // (Render'da uygulama bir vekil sunucunun arkasında çalıştığı için kendi adresini http sanabilir.)
    document.Servers = [];
    return Task.CompletedTask;
}));

var app = builder.Build();

// Uygulama açılırken veritabanında eksik migration varsa uygular.
// Böylece canlıya yeni bir sürüm çıkınca tablolar da kendiliğinden güncellenir.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// API belgesi ve onu okunur hale getiren Swagger sayfası (/swagger) canlıda da açık.
app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Nereyiz Score API v1");
    options.DocumentTitle = "Nereyiz Score API";

    // Canlıda sayfadan yalnızca okuma (GET) istekleri denenebilir. Skor yazan istekler belgelenir
    // ama sayfadan gönderilemez; böylece ziyaretçiler gerçek sıralamaya kolayca deneme skoru yazamaz.
    if (!app.Environment.IsDevelopment())
    {
        options.SupportedSubmitMethods(SubmitMethod.Get);
    }
});

app.UseCors();

// API'nin ana adresini açan kişi doğrudan belgeyi görsün.
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.MapControllers();

app.Run();

// Testlerin uygulamayı başlatabilmesi için Program sınıfını dışarıya açıyoruz.
public partial class Program { }
