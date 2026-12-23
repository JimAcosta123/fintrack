# --- Compilacion ---
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY FinTrack.Api.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish --no-restore -p:UseAppHost=false

# --- Ejecucion (imagen Alpine: pequena y con wget para el healthcheck) ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
WORKDIR /app

# La base SQLite vive en un volumen que debe pertenecer al usuario sin privilegios
RUN mkdir -p /data && chown "$APP_UID" /data
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:5100 \
    ConnectionStrings__DefaultConnection="Data Source=/data/fintrack.db"
VOLUME /data
EXPOSE 5100

# No se ejecuta como root
USER $APP_UID

HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 \
  CMD wget -qO- http://localhost:5100/api/health || exit 1

ENTRYPOINT ["dotnet", "FinTrack.Api.dll"]
