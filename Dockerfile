# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY RaceTech.sln ./
COPY RaceTech/RaceTech.csproj RaceTech/
RUN dotnet restore RaceTech/RaceTech.csproj

COPY RaceTech/ RaceTech/
RUN dotnet publish RaceTech/RaceTech.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_URLS=http://+:8080 \
    PORT=8080 \
    DatabaseProvider=Sqlite \
    ConnectionStrings__DefaultConnection="Data Source=/app/data/RaceTech.db" \
    DataProtection__KeysPath=/app/keys

EXPOSE 8080

COPY --from=build /app/publish .

USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /app/data /app/keys \
    && chown -R $APP_UID:$APP_UID /app /app/data /app/keys
USER $APP_UID

HEALTHCHECK --interval=15s --timeout=5s --start-period=20s --retries=5 \
    CMD curl --fail --silent http://127.0.0.1:8080/health || exit 1

ENTRYPOINT ["dotnet", "RaceTech.dll"]
