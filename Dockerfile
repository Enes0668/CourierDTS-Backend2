# --- Build stage ---
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["CourierDTS/CourierDTS.csproj", "CourierDTS/"]
RUN dotnet restore "CourierDTS/CourierDTS.csproj"

COPY . .
WORKDIR /src/CourierDTS
RUN dotnet publish -c Release -o /app/publish --no-restore

# --- Runtime stage ---
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# Render (ve benzeri platformlar) PORT ortam değişkenini kendisi veriyor,
# yerelde Docker ile çalıştırırken de 8080'e düşüyor.
ENV ASPNETCORE_ENVIRONMENT=Production

# Render'ın (ve pek çok konteynerli host'un) paylaşımlı node'larında sistem
# geneli inotify limiti (fs.inotify.max_user_instances) çok düşük/dolu
# kalabiliyor - .NET'in appsettings.json'u izlemek için varsayılan olarak
# kullandığı native FileSystemWatcher bu limite takılınca uygulama
# "IOException: configured user limit (128) on inotify instances" hatasıyla
# hiç açılmadan crash oluyordu. Polling tabanlı izleyiciye geçmek native
# inotify kullanmadığı için bu sorunu tamamen ortadan kaldırıyor - appsettings
# zaten runtime'da elle değiştirilmiyor, polling'in gecikmesi önemli değil.
ENV DOTNET_USE_POLLING_FILE_WATCHER=true

ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} dotnet CourierDTS.dll"]
