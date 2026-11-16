FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY FinTrack.Api.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:5100
ENV ConnectionStrings__DefaultConnection="Data Source=/data/fintrack.db"
VOLUME /data
EXPOSE 5100
ENTRYPOINT ["dotnet", "FinTrack.Api.dll"]
