# RaceTech server deployment manual

Linux-first install and operations guide for Rafael's Ubuntu/Debian lab server (`nasrace`). The production stack is Docker Compose: RaceTech plus PostgreSQL 16. The published host port is **8088**.

Local SQLite development is covered in `README.md`. This manual is for the shared lab server.

## 1. Server Prerequisites

Install unzip, Git, Docker Engine, and the Docker Compose plugin. Git is required only for Option B.

```bash
sudo apt-get update
sudo apt-get install -y ca-certificates curl git gnupg unzip
sudo install -m 0755 -d /etc/apt/keyrings
. /etc/os-release
sudo curl -fsSL "https://download.docker.com/linux/${ID}/gpg" -o /etc/apt/keyrings/docker.asc
sudo chmod a+r /etc/apt/keyrings/docker.asc
echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/${ID} ${VERSION_CODENAME} stable" | sudo tee /etc/apt/sources.list.d/docker.list > /dev/null
sudo apt-get update
sudo apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
sudo usermod -aG docker "$USER"
```

Log out and back in so the `docker` group membership applies, then confirm:

```bash
git --version
docker --version
docker compose version
```

## 2. Fresh Installation on Linux Server

### Option A: Deploy from `RaceTech_V2026_Server_Deploy.zip`

Use this path when `nasrace` should not need GitHub authentication. Copy the zip onto the server with `scp`, USB, or a file share, then unpack and start Compose.

From a workstation that already has the zip:

```bash
scp RaceTech_V2026_Server_Deploy.zip USER@nasrace:~/
```

On `nasrace`:

```bash
unzip RaceTech_V2026_Server_Deploy.zip
cd RaceTech_V2026
cp .env.example .env && nano .env
docker compose up -d --build
sudo ufw allow 8088/tcp
curl -i http://127.0.0.1:8088/health
```

The zip contains the application source, `Dockerfile`, `docker-compose.yml`, `.env.example`, and this manual. It does not contain `.git/`, `bin/`, `obj/`, `.env`, or local SQLite `.db` files.

### Option B: Deploy from GitHub

Clone the repository. Use a GitHub Personal Access Token if the server does not already have Git credentials, or sign in with the GitHub CLI.

```bash
# GitHub CLI
sudo apt-get install -y gh
gh auth login
gh repo clone racees90/RaceTech_V2026
cd RaceTech_V2026

# HTTPS clone with a Personal Access Token
# git clone https://<GITHUB_USERNAME>:<PERSONAL_ACCESS_TOKEN>@github.com/racees90/RaceTech_V2026.git
# cd RaceTech_V2026

git checkout cursor/metrology-lab-dashboard-fb18
cp .env.example .env && nano .env
docker compose up -d --build
sudo ufw allow 8088/tcp
curl -i http://127.0.0.1:8088/health
```

### `.env` values for either option

Set at least:

```bash
POSTGRES_PASSWORD=choose-a-strong-unique-password
APP_PORT=8088
```

Optional first-Admin seed, if you do not want to register the first account in the browser:

```bash
ADMIN_EMAIL=admin@lab.local
ADMIN_PASSWORD=choose-a-strong-admin-password
```

Compose uses host networking during `dotnet restore` so NuGet is reached through the server network instead of the Docker bridge. After `docker compose up -d --build`, confirm the containers:

```bash
docker compose ps
```

PostgreSQL data lives in the named volume `racetech-pgdata`. Data Protection keys live in `racetech-keys`. Both survive container rebuilds.

## 3. Firewall & LAN / Wi-Fi Access

Allow the published port, then verify the health endpoint on the server:

```bash
sudo ufw allow 8088/tcp
sudo ufw status
curl -i http://127.0.0.1:8088/health
```

Print the LAN / Wi-Fi URL for phones and lab PCs:

```bash
echo "http://$(hostname -I | awk '{print $1}'):8088"
```

Open that URL from another device on the same network. If UFW is inactive, enable it only after you have allowed SSH and 8088:

```bash
sudo ufw allow OpenSSH
sudo ufw allow 8088/tcp
sudo ufw enable
```

## 4. First-Time Admin Setup & User Management

RaceTech uses three roles: `Admin`, `Technician`, and `Customer`.

1. If `ADMIN_EMAIL` and `ADMIN_PASSWORD` were set in `.env` before the first start, Compose seeds that Admin account.
2. Otherwise open the site and **Register** the first account. That first registered user becomes `Admin`.
3. After an Admin exists, public registration closes. Later users must be created from the **Admin** tab.

Create lab accounts:

1. Sign in as Admin.
2. Open **Admin**.
3. Choose **Add User**.
4. Enter email and a temporary password.
5. Set Role to `Technician` or `Customer`.
6. For a `Customer` account, link the matching Customer record so the user can view only that customer's instruments and certificates.

Customers are view-only. Technicians can create and edit lab records they own. Admins can see every record and manage users.

To set a temporary password later: **Admin** → open the user → **Set temporary password**. Admins can also generate a one-time reset link from the same page.

## 5. Updating an Existing Server Installation

Named volumes keep PostgreSQL data and sign-in keys. Keep the existing `.env` file.

If the server was installed from the zip, copy the new archive over and unpack it on top of the existing folder:

```bash
unzip -o RaceTech_V2026_Server_Deploy.zip
cd RaceTech_V2026
docker compose up -d --build
docker compose ps
curl -i http://127.0.0.1:8088/health
```

If the server was installed from GitHub:

```bash
cd RaceTech_V2026
git fetch origin
git checkout cursor/metrology-lab-dashboard-fb18
git pull origin cursor/metrology-lab-dashboard-fb18
docker compose up -d --build
docker compose ps
curl -i http://127.0.0.1:8088/health
```

If the existing `.env` still has `APP_PORT=8085`, change it to `APP_PORT=8088` before rebuilding, then reopen the firewall for 8088.

Startup applies additive schema upgrades for catalog, Identity, workflow, and Uncertainty Model tables. Do not run `docker compose down -v` during an update.

## 6. Database Backup & Restore

Back up PostgreSQL to a dated SQL file:

```bash
docker compose exec -T db pg_dump -U racetech racetech > "racetech-$(date +%F).sql"
ls -l racetech-*.sql
```

Copy the dump off the server if you keep off-box backups.

**Warning:** restore replaces the current RaceTech database contents. Take a fresh backup first. Do not restore unless you intend to overwrite live lab records.

```bash
# WARNING: destructive restore. This overwrites the current racetech database.
docker compose exec -T db psql -U racetech -d racetech -c "DROP SCHEMA public CASCADE; CREATE SCHEMA public;"
cat racetech-2026-12-28.sql | docker compose exec -T db psql -U racetech racetech
docker compose restart app
```

**Warning:** `docker compose down -v` deletes PostgreSQL data and Data Protection keys. Use it only when you intend to reset the server to an empty database.

## 7. Email Password Recovery

Forgot Password is on the login page for every role. Delivery uses SMTP. If SMTP is not configured, the app still starts and the Forgot Password page tells the user to contact an administrator.

Set `PUBLIC_BASE_URL` to the address people type in the browser, for example `http://192.168.1.10:8088` on the LAN or `https://lab.example.com` behind Cloudflare Tunnel. Reset links are built from that value so they stay correct behind a proxy.

### Brevo (recommended free option)

1. Create a free Brevo account and an SMTP key.
2. Add these lines to `.env`:

```bash
PUBLIC_BASE_URL=http://YOUR-LAN-IP:8088
SMTP_HOST=smtp-relay.brevo.com
SMTP_PORT=587
SMTP_USERNAME=your-brevo-smtp-login
SMTP_PASSWORD=your-brevo-smtp-key
SMTP_FROM_ADDRESS=lab@example.com
SMTP_FROM_NAME=RaceTech
SMTP_TLS_MODE=StartTls
```

Port `465` uses implicit TLS (`SMTP_TLS_MODE=SslOnConnect`). Port `2525` also works with STARTTLS if 587 is blocked.

3. If the domain DNS is on Cloudflare, add Brevo's records in the Cloudflare DNS tab:
   - the DKIM TXT/CNAME records Brevo shows for the domain
   - the Brevo SPF include, typically `include:spf.brevo.com`, merged into the existing SPF TXT record
   - a DMARC TXT record such as `_dmarc` = `v=DMARC1; p=none`
   Keep those records DNS-only (grey cloud) unless Brevo says otherwise.

4. Recreate the app:

```bash
docker compose up -d
docker compose ps
```

5. Sign in as Admin, open **Admin**, and click **Send test email**.

### Gmail with an app password

```bash
PUBLIC_BASE_URL=http://YOUR-LAN-IP:8088
SMTP_HOST=smtp.gmail.com
SMTP_PORT=587
SMTP_USERNAME=your-gmail-address
SMTP_PASSWORD=your-16-character-app-password
SMTP_FROM_ADDRESS=your-gmail-address
SMTP_FROM_NAME=RaceTech
SMTP_TLS_MODE=StartTls
```

Amazon SES and other SMTP providers use the same variables with that provider's host, port, and TLS mode.

### Admin fallback and container password reset

If email is down, open **Admin** → **Manage** and either set a temporary password or **Generate one-time reset link**.

To reset an Admin password from the server without putting the password on the command line:

```bash
docker compose exec app dotnet RaceTech.dll reset-admin-password --email admin@lab.local
```

The command prompts for the new password. Do not pass the password as an argument.

## 8. Troubleshooting & Useful Commands

Container status:

```bash
docker compose ps
```

Follow application logs:

```bash
docker compose logs -f app
```

Follow database logs:

```bash
docker compose logs -f db
```

Restart without deleting data:

```bash
docker compose restart
```

Change the published port:

```bash
nano .env          # set APP_PORT=8088 or another free port
docker compose up -d
sudo ufw allow 8088/tcp
```

Check whether the port is listening and whether the firewall allows it:

```bash
sudo ss -ltnp | grep 8088
sudo ufw status verbose
curl -i http://127.0.0.1:8088/health
```

If `docker compose up -d --build` fails during `dotnet restore` with NuGet or DNS timeouts, confirm `docker-compose.yml` still has `build.network: host`, then rebuild.

If the health check fails after an update, inspect `docker compose logs -f app` and confirm PostgreSQL is healthy in `docker compose ps`.
