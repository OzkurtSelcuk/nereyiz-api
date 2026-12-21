# Nereyiz Score API

[![Tests](https://github.com/OzkurtSelcuk/nereyiz-api/actions/workflows/tests.yml/badge.svg)](https://github.com/OzkurtSelcuk/nereyiz-api/actions/workflows/tests.yml)

[Nereyiz?](https://github.com/OzkurtSelcuk/nereyiz) coğrafya oyununun skorlarını kaydeden ve sıralamaları sunan REST API.

Oyunun skorları önceden Supabase'deki SQL fonksiyonlarıyla kaydediliyordu. Bu proje aynı işi ASP.NET Core ile yazılmış ayrı bir sunucuya taşıdı; oyun artık canlıda bu API'yi kullanıyor. Amaç, hile yapılmış skorların sıralamaya girmesini sunucu tarafında engellemek: oyunun ne kadar sürdüğünü oyuncu değil sunucu ölçüyor ve imkânsız derecede hızlı bitirilen oyunları reddediyor.

**Kullanılanlar:** C#, ASP.NET Core 9, Entity Framework Core, PostgreSQL, Docker, xUnit, OpenAPI (Swagger), GitHub Actions

**API belgesi (canlı):** https://nereyiz-api.onrender.com/swagger. Tüm uç noktalar, istek ve cevap alanları ve hata kodları burada. Sayfadan okuma istekleri (sıralamalar) denenebilir; skor yazan istekler belgelenir ama gerçek sıralamaya deneme skoru girmesin diye canlıda sayfadan gönderilemez.

## Nasıl çalışır?

1. Oyun başlarken istemci `POST /runs` gönderir. Sunucu bir kayıt açar ve başlangıç saatini kendisi yazar.
2. Oyun bitince istemci skoru `POST /runs/{id}/finish` ile gönderir. Sunucu süreyi hesaplar ve kuralları kontrol eder.
3. Skor bir takma adla yayınlanırsa sıralamada görünür.

### Oyun modları ve kurallar

| Mod | Soru sayısı | Süre sınırı | Cevap başına en az |
|---|---|---|---|
| Günlük (`daily`) | 10 | 30 dakika | 1 saniye |
| Yazarak bil (`typing`) | Bölgedeki ülke sayısı (ör. Avrupa 47) | Bölgeye göre 3–15 dakika | 0,5 saniye |

- Bir oyuncu dakikada en fazla 15 oyun başlatabilir.
- Günlük oyun, Türkiye saatine göre günde bir kez oynanabilir.
- Bir oyun yalnızca bir kez bitirilebilir. Skor, bitirirken ya da sonraki bir saat içinde yayınlanabilir.
- Takma ad 1–20 karakter olmalı. 0 puanlık oyunlar sıralamaya girmez.

## Endpoint'ler

| İstek | Ne yapar? |
|---|---|
| `POST /runs` | Oyun başlatır. Gövde: `{ "playerId": "...", "mode": "typing", "kind": "flags", "region": "europe" }` |
| `POST /runs/{id}/finish` | Oyunu bitirir. Gövde: `{ "score": 7, "nickname": "Selçuk" }` (takma ad isteğe bağlı) |
| `POST /runs/{id}/publish` | Bitmiş bir oyunun skorunu sonradan yayınlar. Gövde: `{ "nickname": "Selçuk" }` |
| `GET /runs/{id}` | Bir oyunun bilgilerini getirir |
| `GET /leaderboards/typing?kind=flags&region=europe` | Yazma sıralaması: her oyuncunun o bölgedeki en iyi skoru |
| `GET /leaderboards/daily?day=2026-12-15` | Günlük sıralama (`day` verilmezse bugün) |
| `GET /health` | Sunucunun çalıştığını gösterir |

Sıralamada yüksek skor önde gelir. Skorlar eşitse daha kısa sürede bitiren öne geçer.

Hatalı isteklerde cevap `{ "error": "too_fast" }` biçimindedir ve uygun HTTP durum koduyla döner. Örneğin hatalı istek için 400, kayıt bulunamadığında 404, oyun zaten bitirilmişse 409, çok sık istekte 429.

Örnek isteklerin hepsi [`Nereyiz.Api.http`](src/Nereyiz.Api/Nereyiz.Api.http) dosyasında. Ayrıntılı belge Swagger sayfasında: yerelde http://localhost:5289/swagger, canlıda yukarıdaki adres. Belgenin kendisi (OpenAPI) `/openapi/v1.json` adresinde.

## Öne çıkan kararlar

- **Aynı anda gelen istekler:** Aynı oyun için aynı anda iki bitirme isteği gelirse ikisi de kabul edilebilirdi. Bunu önlemek için bitirme işlemi tek bir koşullu `UPDATE ... WHERE "FinishedAt" IS NULL` sorgusuyla yapılıyor. "Günde bir günlük oyun" kuralı da veritabanında benzersiz bir indeksle korunuyor. İkisi de aynı anda 20 istek gönderen testlerle deneniyor.
- **Saat:** Kod şu anki zamanı doğrudan değil, `TimeProvider` üzerinden okuyor. Testler sahte bir saati ileri sararak "30 dakika geçti" gibi durumları beklemeden deneyebiliyor.
- **SQL injection:** Sıralama sorgusundaki değerler SQL metnine eklenmiyor, ayrı parametre olarak gönderiliyor.
- **Veritabanı değişiklikleri:** Tablolar EF Core migration'larıyla oluşturuluyor. Her değişiklik `Migrations` klasöründe adım adım kayıtlı.

## Çalıştırma

Gerekenler: [.NET 9 SDK](https://dotnet.microsoft.com/download), [Docker Desktop](https://www.docker.com/products/docker-desktop/) ve EF Core komut satırı aracı:

```powershell
dotnet tool install --global dotnet-ef
```

1. PostgreSQL'i başlat:
   ```powershell
   docker compose up -d
   ```
2. Tabloları oluştur:
   ```powershell
   dotnet ef database update --project src/Nereyiz.Api
   ```
3. API'yi başlat. Adres: http://localhost:5289
   ```powershell
   dotnet run --project src/Nereyiz.Api
   ```

İşin bitince veritabanını durdurmak için `docker compose down` yeterli. Veriler silinmez.

`compose.yaml` ve `appsettings.Development.json` içindeki şifre yalnızca yerel geliştirme veritabanı içindir.

## Canlıya alma

Proje kökündeki `Dockerfile` ile derlenip herhangi bir Docker destekli serviste çalıştırılabilir. Uygulama açılırken eksik migration'ları kendisi uygular.

Canlıda verilmesi gereken ortam değişkenleri:

| Değişken | Açıklama |
|---|---|
| `ConnectionStrings__Default` | PostgreSQL bağlantısı, ör. `Host=...;Database=...;Username=...;Password=...;SSL Mode=Require` |
| `PORT` | Dinlenecek port. Verilmezse 8080. Render gibi servisler bunu kendisi verir. |

API'ye tarayıcıdan istek atabilecek siteler `appsettings.json` içindeki `AllowedOrigins` listesinde.

## Testler

```powershell
dotnet test
```

61 test:
- **24 birim testi:** oyun kuralları, takma ad kontrolü, Türkiye saatine göre gün değişimi.
- **37 entegrasyon testi:** API'yi bellekte başlatıp gerçek HTTP istekleri gönderir; tarayıcı izinleri (CORS) ve API belgesinin (OpenAPI/Swagger) açık olması dahil.

Testler her push'ta GitHub Actions'ta da çalışır; orada geçici bir PostgreSQL açılır.

Entegrasyon testleri, Docker'daki PostgreSQL üzerinde ayrı bir `nereyiz_test` veritabanı kullanır ve bu veritabanını her çalıştırmada sıfırdan kurar. Bu yüzden testlerden önce `docker compose up -d` gerekir.

## Proje yapısı

```
src/Nereyiz.Api/
├── Controllers/    RunsController (oyun başlatma, bitirme, yayınlama), LeaderboardsController
├── Models/         GameRun (veritabanı tablosu), GameRules (oyun kuralları), istek ve cevap tipleri
├── Data/           AppDbContext (EF Core)
└── Migrations/     Veritabanı değişiklikleri
tests/Nereyiz.Api.Tests/
├── GameRulesTests.cs      Birim testleri
├── RunsTests.cs           Oyun endpoint'lerinin testleri
├── LeaderboardsTests.cs   Sıralama testleri
├── CorsTests.cs           Tarayıcı izinleri
└── OpenApiTests.cs        API belgesi ve Swagger sayfası
```

## Sınırlar ve sonraki adımlar

- Oyuncu kimliği tarayıcının ürettiği anonim bir kimlik. Biri her istekte yeni bir kimlik üreterek oyuncu başına sınırları aşabilir. Bunun kalıcı çözümü giriş sistemi.
- Yarım bırakılan eski oyun kayıtları henüz silinmiyor.
