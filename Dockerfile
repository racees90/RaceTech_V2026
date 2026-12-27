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
    ConnectionStrings__DefaultConnection="Data Source=/app/data/RaceTech.db"

EXPOSE 8080

COPY --from=build /app/publish .

USER root
RUN mkdir -p /app/data && chown -R $APP_UID:$APP_UID /app /app/data
USER $APP_UID

ENTRYPOINT ["dotnet", "RaceTech.dll"]
