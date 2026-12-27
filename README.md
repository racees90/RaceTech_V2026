# RaceTech

ASP.NET Core 8 Razor Pages app for customer, micrometer, and calibration records.

Local development defaults to **SQLite** so the app runs on Ubuntu 24.04 and other Linux hosts. **SQL Server** remains available through configuration or environment variables.

## Prerequisites (Ubuntu 24.04)

```bash
sudo apt-get update
sudo apt-get install -y wget ca-certificates
wget https://dot.net/v1/dotnet-install.sh -O /tmp/dotnet-install.sh
bash /tmp/dotnet-install.sh --channel 8.0
echo 'export DOTNET_ROOT="$HOME/.dotnet"' >> ~/.bashrc
echo 'export PATH="$HOME/.dotnet:$PATH"' >> ~/.bashrc
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"
dotnet --version
```

Install the SDK from [Microsoft's .NET 8 Linux instructions](https://learn.microsoft.com/dotnet/core/install/linux-ubuntu) if you prefer the distro packages.

## Clone and run locally

```bash
git clone https://github.com/racees90/RaceTech_V2026.git
cd RaceTech_V2026
git checkout cursor/linux-sqlite-ready-71a8

dotnet restore RaceTech.sln
dotnet build RaceTech.sln
dotnet run --project RaceTech/RaceTech.csproj
```

Open [http://localhost:5000](http://localhost:5000).

On first start the app creates `RaceTech/RaceTech.db` and initializes the schema. Customer, micrometer, and calibration pages are available without SQL Server or LocalDB.

HTTPS is optional on Linux. The default `RaceTech` launch profile uses HTTP. To use the ASP.NET Core development certificate:

```bash
dotnet dev-certs https --trust
dotnet run --project RaceTech/RaceTech.csproj --launch-profile RaceTechHttps
```

## SQL Server

Keep SQLite for local Linux work. Switch to SQL Server with environment variables:

```bash
export DatabaseProvider=SqlServer
export ConnectionStrings__DefaultConnection='Server=localhost,1433;Database=RaceTech;User Id=sa;Password=Your_password123;TrustServerCertificate=True;MultipleActiveResultSets=true'
dotnet run --project RaceTech/RaceTech.csproj
```

On Windows, LocalDB is still available:

```bash
export DatabaseProvider=SqlServer
```

`ConnectionStrings:SqlServerConnection` in `RaceTech/appsettings.json` keeps the original LocalDB connection string.

SQL Server startup applies EF Core migrations. SQLite uses `EnsureCreated()` because the checked-in migration is SQL Server-specific.

## Docker

```bash
docker build -t racetech .
docker run --rm -p 8080:8080 racetech
```

Open [http://localhost:8080](http://localhost:8080).

The container listens on `PORT` (default `8080`) and stores SQLite at `/app/data/RaceTech.db`. For a persistent database:

```bash
docker run --rm -p 8080:8080 -v racetech-data:/app/data racetech
```

To run the container against SQL Server:

```bash
docker run --rm -p 8080:8080 \
  -e DatabaseProvider=SqlServer \
  -e ConnectionStrings__DefaultConnection='Server=host.docker.internal,1433;Database=RaceTech;User Id=sa;Password=Your_password123;TrustServerCertificate=True;MultipleActiveResultSets=true' \
  racetech
```

## Render and other free container hosts

1. Create a new Web Service from this repository.
2. Use the included `Dockerfile`.
3. Leave the start command empty so the image entrypoint runs.
4. Render sets `PORT` automatically. The app binds to that port.

SQLite on Render is ephemeral unless you attach a persistent disk and point `ConnectionStrings__DefaultConnection` at a path on that disk, for example `Data Source=/var/data/RaceTech.db`. For production, prefer SQL Server or another managed database.

## SendGrid

Email confirmation uses SendGrid when `AuthMessageSenderOptions:SendGridKey` is set. Store the key in user secrets or environment variables; do not commit it.

```bash
dotnet user-secrets set "AuthMessageSenderOptions:SendGridKey" "YOUR_SENDGRID_KEY" --project RaceTech/RaceTech.csproj
dotnet user-secrets set "AuthMessageSenderOptions:SendGridUser" "YOUR_SENDGRID_USER" --project RaceTech/RaceTech.csproj
```

If the key is empty, registration still succeeds and the email send is skipped.
