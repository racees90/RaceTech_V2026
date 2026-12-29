# RaceTech

ASP.NET Core 8 Razor Pages metrology lab for customers, dimensions, multi-tool instruments, and calibration certificates. Existing micrometer workflows remain available alongside the expanded catalog.

Local development defaults to **SQLite**. The Linux lab server deployment uses **Docker Compose + PostgreSQL 16**, shared lab data, per-user sign-in, and browser offline queueing when Wi-Fi drops.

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

## Clone and run locally with SQLite

Use this on `racevm` or any Linux workstation:

```bash
git clone https://github.com/racees90/RaceTech_V2026.git
cd RaceTech_V2026
git checkout cursor/metrology-lab-dashboard-fb18

dotnet restore RaceTech.sln
dotnet build RaceTech.sln
dotnet test RaceTech.sln
dotnet run --project RaceTech/RaceTech.csproj
```

Open [http://localhost:5000](http://localhost:5000). Register an account, then use the Lab Dashboard, Dimensions, Instruments, Calibrations, Customers, and the original Micrometer pages.

On first start the app creates `RaceTech/RaceTech.db` and initializes the schema. Data Protection keys are stored in `RaceTech/keys`.

HTTPS is optional on Linux. The default `RaceTech` launch profile uses HTTP. To use the ASP.NET Core development certificate:

```bash
dotnet dev-certs https --trust
dotnet run --project RaceTech/RaceTech.csproj --launch-profile RaceTechHttps
```

Health check:

```bash
curl -i http://localhost:5000/health
```

## Linux server deployment with Docker Compose and PostgreSQL

Install Docker Engine and the Compose plugin, then from the repository root:

```bash
cp .env.example .env
nano .env   # set POSTGRES_PASSWORD to a strong unique value
docker compose up -d --build
docker compose ps
curl -i http://127.0.0.1:8088/health
```

The app container listens on port `8080` internally and is published on host port `8088` by default (`${APP_PORT:-8088}:8080`) so it does not collide with services already using `8080`, `8081`, `8085`, `8090`, or `8100`. Other machines on the lab Wi-Fi can open `http://<server-lan-ip>:8088`. Change the published port with one line in `.env`:

```bash
APP_PORT=8088
```

The full Ubuntu/Linux install, update, backup, and operations steps for `nasrace` are in [`SERVER_DEPLOYMENT_MANUAL.md`](SERVER_DEPLOYMENT_MANUAL.md). The preferred server path is to copy `RaceTech_V2026_Server_Deploy.zip` onto `nasrace` and unpack it, so the server does not need GitHub authentication.

Compose starts:

- `db`: PostgreSQL 16 Alpine with a named volume `racetech-pgdata`
- `app`: RaceTech, waiting until PostgreSQL is healthy, with Data Protection keys in `racetech-keys`

Users stay signed in across container restarts because the keys volume is persisted.

### Database backup

```bash
docker compose exec -T db pg_dump -U racetech racetech > "racetech-$(date +%F).sql"
```

Restore example:

```bash
cat racetech-2026-12-27.sql | docker compose exec -T db psql -U racetech racetech
```

### Stop or update

```bash
docker compose down
git pull
docker compose up -d --build
```

`docker compose down` keeps the named volumes. Use `docker compose down -v` only when you intend to erase PostgreSQL data and Data Protection keys.

## Offline entry and reconnect sync

When a signed-in user loses Wi-Fi, Create forms for Customer, Micrometer, Calibration, Dimension, Instrument, and Instrument Calibration store the entry in the browser's IndexedDB with a `ClientSyncId`. The status pill shows `Offline` or `Pending sync (N)`. When the server is reachable again, queued items sync automatically, or the user can click **Sync now**. Retrying the same `ClientSyncId` does not create a duplicate row.

Calibrations queued offline still need a customer and instrument or micrometer that already exist on the server.

On startup, empty catalogs are seeded with Dimensional, Force, and Temperature dimensions plus common tool types. Existing micrometers are copied into the Instruments catalog so dashboard counts stay complete.

## Roles, Admin users, and password recovery

RaceTech uses three Identity roles: `Admin`, `Technician`, and `Customer`.

- The first account on a fresh database becomes `Admin`. Optional `ADMIN_EMAIL` / `ADMIN_PASSWORD` can also seed that first Admin.
- After an Admin exists, public registration closes. Admins add users from the **Admin** tab.
- Technicians see only records they created. Customers are view-only and limited to their linked Customer record.
- Users of every role can use **Forgot password** on the login page. SMTP is the primary delivery path; SendGrid remains optional. Until email is configured, an Admin can set a temporary password or generate a one-time reset link.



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

SQL Server startup applies EF Core migrations, then adds any missing audit/sync columns. SQLite and PostgreSQL use `EnsureCreated()` plus the same additive schema upgrade because the checked-in migration is SQL Server-specific.

## Single-container SQLite Docker

The image still defaults to SQLite if you run it without Compose:

```bash
docker build -t racetech .
docker run --rm -p 8080:8080 -v racetech-data:/app/data -v racetech-keys:/app/keys racetech
```

Open [http://localhost:8080](http://localhost:8080).

## PostgreSQL without Compose

```bash
export DatabaseProvider=PostgreSQL
export ConnectionStrings__DefaultConnection='Host=localhost;Port=5432;Database=racetech;Username=racetech;Password=your-strong-password'
dotnet run --project RaceTech/RaceTech.csproj
```

## Email and password recovery

Password recovery uses SMTP (`SMTP_HOST`, `SMTP_PORT`, `SMTP_USERNAME`, `SMTP_PASSWORD`, `SMTP_FROM_ADDRESS`, `SMTP_FROM_NAME`, `SMTP_TLS_MODE`). Set `PUBLIC_BASE_URL` when reset links must use an external host. SendGrid remains optional when `AuthMessageSenderOptions:SendGridKey` is set. Store secrets in environment variables; do not commit them.

```bash
dotnet user-secrets set "AuthMessageSenderOptions:SendGridKey" "YOUR_SENDGRID_KEY" --project RaceTech/RaceTech.csproj
dotnet user-secrets set "AuthMessageSenderOptions:SendGridUser" "YOUR_SENDGRID_USER" --project RaceTech/RaceTech.csproj
```

If the key is empty, registration still succeeds and the email send is skipped.
