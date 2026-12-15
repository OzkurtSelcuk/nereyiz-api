# API'nin canlıda çalışacağı imaj. İki aşamalı:
# 1) .NET SDK imajında kod derlenir, 2) yalnızca derlenmiş dosyalar küçük çalışma imajına kopyalanır.

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Önce yalnızca proje dosyası kopyalanır: paketler değişmedikçe bu adım önbellekten gelir.
COPY src/Nereyiz.Api/Nereyiz.Api.csproj src/Nereyiz.Api/
RUN dotnet restore src/Nereyiz.Api/Nereyiz.Api.csproj

COPY src/ src/
RUN dotnet publish src/Nereyiz.Api/Nereyiz.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app .

# PORT verilmezse 8080'i dinler. Render gibi servisler PORT değişkenini kendisi verir.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Uygulama root yerine imajdaki sınırlı yetkili kullanıcıyla çalışır.
USER $APP_UID

ENTRYPOINT ["dotnet", "Nereyiz.Api.dll"]
