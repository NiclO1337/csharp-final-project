# Deploying Orbit to Azure (free tier)

Step-by-step guide for the deploy step in the build plan. Written 2026-12-01.
The Azure portal changes its labels and layout often: if a button or option
below has moved or been renamed, look for the closest match and update this
file.

**Goal:** Orbit runs on Azure for **0 kr**.

| Part | Service | Free tier |
|------|---------|-----------|
| Web app | Azure App Service, **Free F1** plan, Windows, .NET 11 | 60 CPU minutes/day, 1 GB RAM, 1 GB storage |
| Database | **Azure SQL Database free offer** (serverless) | 100,000 vCore seconds, 32 GB data and 32 GB backup per month, per database |
| Logs | **Log stream only** (live) | Free. No stored logs, no Application Insights, no Log Analytics |

---

## 1. Know the free-tier limits

### App Service F1
- **60 CPU minutes per day.** This quota is shared by *all* Free apps in the
  same region and subscription. Stop or delete old Free apps from other
  projects in the same region. If the quota runs out, the app shows
  "Quota exceeded" and stops until the next day.
- **No "Always On":** the app falls asleep when idle. The first visit after a
  break is slow (cold start). That's normal.
- No deployment slots, **no custom domains** (that needs a paid plan, e.g. B1),
  no SLA. The app itself lives on the free `*.azurewebsites.net` address; the
  nice address `orbit.niclashugdahl.dev` redirects there (section 9).

### Azure SQL Database free offer
- Free forever, with monthly limits: 100,000 vCore seconds of compute, 32 GB
  data and 32 GB backup storage per database (up to 10 free databases per
  subscription).
- **"Behavior when free limit reached" must be "Auto-pause the database until
  next month".** Then we are never charged, but the database stays offline for
  the rest of the month if the limit is used up. The other option ("Continue
  using database for additional charges") **costs money**.
- The database **auto-pauses after about 1 hour with no connections** and
  wakes up on the next connection. While it is awake, it uses at least 0.5
  vCore, so 100,000 vCore seconds ≈ **55 hours awake per month**. That's
  plenty for us, *as long as the database can fall asleep*:
  - Do **not** leave SQL Server Management Studio, Azure Data Studio or Visual
    Studio's SQL Server Object Explorer connected to the Azure database. An
    open connection keeps it awake.
  - The app must not have background jobs or health checks that query the
    database regularly.
  - Develop against **LocalDB** on your own machine; only the deployed app
    uses the Azure database.
- **Waking up takes a moment.** The first request after a pause can be slow or
  fail once. The app uses EF Core's retry-on-failure for this (see section 6).

### Logs: only Log stream
- **Application Insights: OFF.** It stores telemetry in a Log Analytics
  workspace, which is billed (there is a small free monthly allowance, but we
  don't want to risk it).
- **No "Diagnostic settings"** sending logs to Log Analytics, Storage or Event
  Hubs.
- **Application logging to Blob storage: OFF** (a storage account costs money).
- **Application logging (Filesystem):** turn it on only when debugging. It
  turns itself off after 12 hours. It is needed for **Log stream** to show our
  app's logs.

---

## 2. Safety net first: a budget alert (one time, ~2 minutes)

1. In the portal, search for **Cost Management** → **Budgets** → **Add**.
2. Scope: your subscription. Amount: for example **10 kr** (or $1), monthly.
3. Alert conditions: **Actual** cost at 50% and 100%, sent to your email.
4. Create. Budgets are free. You get an email if anything starts costing
   money, so you can stop it.

---

## 3. Create the resources (Azure portal)

Use one **resource group** for everything, so it is easy to find, and easy
to delete after the course if you want.

### 3.1 Resource group
1. Search **Resource groups** → **Create**.
2. Name: `rg-orbit`. Region: **Sweden Central** (closest to us). If the F1 plan
   or the SQL free offer is not offered there in the steps below, use
   **North Europe** for everything instead. **Keep everything in the same
   region.**
3. **Review + create** → **Create**.

### 3.2 Azure SQL Database (free offer)
1. Search **SQL databases** → **Create**.
2. At the top, click **Apply offer** on the free-offer banner. You should see
   **"Free offer applied!"** and an estimated cost of **0**.
3. **Basics**
   - Resource group: `rg-orbit`.
   - Database name: `orbit-db`.
   - Server: **Create new**
     - Server name: `orbit-sql-<something unique>` (lowercase, globally unique).
     - Location: same region as the resource group.
     - Authentication method: **Use SQL authentication** (simplest to
       start with).
     - Server admin login: for example `orbitadmin`. Password: a **long, strong
       password**. Save both in your password manager. **Never put them in
       the repo.**
   - **Behavior when free limit reached: "Auto-pause the database until next
     month"** ← important.
4. **Review + create**: check that the cost summary still says the free offer
   is applied (0 cost) → **Create**. This takes a few minutes. With the free
   offer the wizard may not show a **Networking** tab. That is fine: networking
   is set on the server afterwards, in the next step.
5. **Networking** (after creation): open the **SQL server** (`orbit-sql-…`,
   not the database) → **Security → Networking**.
   - **Public network access: Selected networks**.
   - **Allow Azure services and resources to access this server**: ticked
     (lets the web app reach the database). It is usually on already: the
     deployment details list a firewall rule called `AllowAllWindowsAzureIps`,
     which is this setting. Any Azure IP can then reach the server, but it
     still needs the SQL login. The tighter options (VNet, private endpoint)
     are not available on F1 or cost money.
   - **Add your client IPv4 address** (lets *your* PC run the migrations in
     section 4). This one is **not** added automatically.
   - **Save**.
6. Optional but recommended: open the database → **Overview** → click the
   **free vCore seconds remaining** value → in **Metrics**, create a (free)
   **alert rule** for *Free amount remaining* below **10,000**.
7. Get the connection string: database → **Settings → Connection strings** →
   **ADO.NET (SQL authentication)**. Copy it and replace `{your_password}` with
   the real password. Keep it in your password manager / a local note that is
   **not** in the repo.

### 3.3 Web App (App Service, Free F1)
1. Search **App Services** → **Create** → **Web App**.
2. **Basics**
   - Resource group: `rg-orbit`.
   - Name: `orbit-<something unique>` → this becomes
     `https://orbit-<something>.azurewebsites.net`.
   - Publish: **Code**.
   - Runtime stack: **.NET 11**.
   - Operating System: **Windows**. (Linux is now the portal's default for .NET
     11. We pick Windows so it matches the Visual Studio publish flow and our
     time-zone code. Either works.)
   - Region: **same as the database**.
   - Pricing plan: **Create new** plan (`asp-orbit`) → **Explore pricing
     plans** / **Change size** → **Dev/Test** → **Free F1** → Select.
     Double-check that it says **F1 / Free**.
3. **Database** tab (if shown): **do not create a database here**. We
   already have one.
4. **Deployment** tab: continuous deployment **Disable** (we publish from
   Visual Studio).
5. **Monitor + secure** / **Monitoring** tab: **Enable Application Insights:
   No** ← important.
6. **Review + create**: check **F1** and **Application Insights: Not enabled**
   → **Create**.

### 3.4 Configure the Web App
Open the web app:
1. **Settings → Environment variables → Connection strings** → **Add**
   - Name: `DefaultConnection` (must match the name in `appsettings.json`).
   - Value: the Azure SQL connection string from 3.2 step 7.
   - Type: **SQLAzure**.
   - **Apply** → **Apply/Confirm**. This overrides the LocalDB connection string
     from `appsettings.json` automatically. ASP.NET Core reads it as
     `ConnectionStrings:DefaultConnection`.
2. **Environment variables → App settings**: add any other production
   settings the build plan needs (for example the seeded admin's email and
   password, and later an AI API key). **Secrets only go here**, never in
   `appsettings.json`.
   - **First admin:** add `Seed__AdminEmail` and `Seed__AdminPassword`, publish,
     open the site once (the app creates the admin when it starts) and log in
     as the admin. Then **delete both settings** and Apply. The admin stays,
     the password no longer sits in the settings, and the app no longer touches
     the database when it starts (so a cold start doesn't wake it). Set both or
     neither: only one of them stops the app with an error. If the email is
     already registered as a normal account, the app does **not** make it an
     admin (Log stream shows a warning).
3. **Settings → Configuration → General settings**: **HTTPS Only: On**,
   Minimum TLS: 1.2 (default). Leave the rest.
4. **Monitoring → App Service logs**
   - Application logging (Filesystem): **Off** normally. Turn **On** (level
     *Information* or *Error*) only while debugging; it switches itself off
     after 12 hours.
   - Application logging (Blob): **Off**.
   - Web server logging: **Off**.
   - **Save**.
5. Do **not** open *Diagnostic settings* or *Application Insights → Enable*.

---

## 4. Create the tables in Azure SQL (run migrations from your PC)

The database starts empty. Apply our EF Core migrations to it once, and again
**before** publishing code that comes with a new migration (section 5). Our
migrations only add tables and columns, which the live code ignores, so
migrating first is safe. Publishing first would make the new code query tables
that don't exist yet (500 errors until you migrate).

1. Your PC's IP must be allowed in the SQL server firewall (added in 3.2). If
   your IP changed: SQL server → **Security → Networking** → **Add your client
   IPv4 address** → Save.
2. In the repo root (PowerShell):
   ```powershell
   dotnet ef database update --project Orbit --connection "<Azure SQL connection string>"
   ```
   Paste the connection string only into this command. Never save it in a
   file in the repo. (`dotnet ef` needs the `dotnet-ef` tool, in the same
   version as our EF Core packages:
   `dotnet tool install --global dotnet-ef --version 11.0.0`. The repo's tool
   manifest is in `Orbit/`, so it isn't found from the repo root.)
3. Expected result: "Done." If it times out, the database was probably asleep:
   wait 1 minute and run it again.
4. Close any tool that is still connected to the Azure database, so it can
   auto-pause. `dotnet ef` disconnects by itself when it prints "Done.", so
   only tools you opened yourself count:
   - **Query editor** in the Azure portal (on the database page)
   - **SQL Server Object Explorer** or **Server Explorer** in Visual Studio,
     if you added the Azure server there
   - **SQL Server Management Studio (SSMS)**
   - The **SQL Server (mssql) extension** in VS Code
5. Check that the password did not end up in your PowerShell history.
   PSReadLine saves your commands to a file. Newer versions skip lines that
   contain words like "password", but older ones (such as the one in Windows
   PowerShell 5.1) do not:
   ```powershell
   Select-String -Path (Get-PSReadLineOption).HistorySavePath -Pattern "Password="
   ```
   No output means you are fine. If it finds the line, open that file, delete
   the line and save. The password never left your PC, so it does not need
   to be changed.

---

## 5. Publish from Visual Studio

1. Right-click the **Orbit** project → **Publish…**
2. Target: **Azure** → **Azure App Service (Windows)** → sign in with your
   Azure account → choose your subscription → select the existing
   `orbit-<something>` app (in `rg-orbit`).
   - **Deployment type: Publish (generates pubxml file)**. Not *CI/CD
     workflows (generates yml file)*: that would set up GitHub Actions to
     deploy on every push and needs Azure credentials stored in GitHub. We
     publish manually from Visual Studio instead.
   - **Finish**.
3. If Visual Studio offers to add **Application Insights** or other
   dependencies on the publish summary page: **skip / do not configure**.
4. On the publish profile summary, check **Show all settings / Edit**:
   - Configuration: **Release**.
   - Target framework: **net11.0**.
   - Deployment mode: **Framework-dependent**. App Service has the .NET 11
     runtime built in.
5. Click **Publish**. When it is done, the browser opens the site.
6. Commit the publish profile? Visual Studio creates
   `Orbit/Properties/PublishProfiles/*.pubxml`. It contains no passwords
   (those go in `*.pubxml.user`, which is git-ignored), so it can be
   committed. Check the file first.

**If the site shows "HTTP Error 500.31 – Failed to find native dependencies"**,
the .NET 11 runtime wasn't found on the server. Change Deployment mode to
**Self-contained**, Target runtime **win-x64**, and publish again.

---

## 6. Things the code must handle (build-plan items)

- **Retry when the database is waking up:** in `Program.cs`,
  `UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure())`.
- **No database calls on a timer** (no background jobs or health checks hitting
  SQL), so auto-pause works.
- **Production secrets** (connection string, seeded admin password, later AI
  key) come from App Service settings, never from `appsettings.json` in git.
- **Logs:** use the normal `ILogger`. ✅ (step 7a) The App Service provider
  isn't in the shared framework, so `Program.cs` calls
  `builder.Logging.AddAzureWebAppDiagnostics()` (package
  `Microsoft.Extensions.Logging.AzureAppServices`). It only logs when running
  in Azure, to `D:\home\LogFiles\Application` (10 MB × 2 files), and writes to
  blob storage only if *Application logging (Blob)* is turned on (keep it
  **Off**). Log stream shows these logs while *Application logging
  (Filesystem)* is On. No Application Insights.
- **Error page:** in production users see the friendly error page, never stack
  traces (already the template default outside Development).

---

## 7. Verify after each deploy

1. Open `https://orbit-<something>.azurewebsites.net`. The first load can take
   **30–60 seconds** (app cold start, plus the database waking up). Refresh once
   if it times out.
2. Register a test user (placeholder email, not real personal data), log in,
   create a card, answer it.
3. If something fails: **App Service logs → Application logging
   (Filesystem): On** → **Monitoring → Log stream** → reproduce the error →
   read the log. Turn it off again afterwards (or let it switch itself off).
4. Check **SQL database → Overview** → free vCore seconds remaining, and that the
   database goes to **Paused** about an hour after you stop using it.

**Before the presentation:** open the site ~5 minutes before you start, to
wake up both the app and the database.

---

## 8. Keeping it free: checklist

- [x] App Service plan is **F1 (Free)**
- [x] SQL database shows **free offer applied** and **Auto-pause the database
      until next month**
- [x] **Application Insights not enabled**; no Log Analytics workspace in
      `rg-orbit`
- [x] No **Diagnostic settings** on the web app or database
- [x] Blob logging **off**; filesystem logging only temporarily
- [x] No other Free web apps in the same region eating the 60 CPU min/day
- [x] No tools left connected to the Azure database
- [x] Budget alert set up in Cost Management
- [ ] Look in `rg-orbit` now and then: it should only contain the **SQL
      server**, the **SQL database**, the **App Service plan** and the **App
      Service**. Anything else (for example an Application Insights or Log
      Analytics resource that was created by accident) → check it and delete it.

---

## 9. Custom address `orbit.niclashugdahl.dev` (Cloudflare, free)

**Why a redirect?** The F1 plan can't bind a custom domain, and Cloudflare's
free plan can't rewrite the `Host` header (that's Enterprise-only), so
Cloudflare can't simply proxy to Azure. The free, robust option is a
**redirect**: people visit `orbit.niclashugdahl.dev` (in the README, CV,
LinkedIn) and land on `orbit-<something>.azurewebsites.net`. *(Alternatives:
a Cloudflare Worker reverse proxy keeps the nice address in the address bar
(C11), or a paid B1 plan gets a real custom domain with a free certificate.)*

1. Cloudflare dashboard → `niclashugdahl.dev` → **DNS → Records → Add record**
   - Type: **AAAA**, Name: `orbit`, IPv6 address: `100::` (a placeholder that
     only exists so Cloudflare answers for this name), Proxy status:
     **Proxied** (orange cloud) → Save.
2. **Rules → Redirect Rules → Create rule** (Single Redirect)
   - Name: `orbit to azure`.
   - When incoming requests match: **Hostname equals `orbit.niclashugdahl.dev`**.
   - Then: URL redirect, **Dynamic**, expression:
     `concat("https://orbit-<something>.azurewebsites.net", http.request.uri.path)`
   - Status code: **302** (temporary, so browsers don't remember it forever
     if we later switch to a real custom domain). **Preserve query string: on.**
   - Deploy.
3. Test: open `https://orbit.niclashugdahl.dev/HowItWorks` → you should land on
   the same page on `azurewebsites.net`. (`.dev` always requires HTTPS;
   Cloudflare's free certificate handles that.)

## 10. Email on `niclashugdahl.dev` (for Should S5, all free)

- **Sending** (password-reset emails): sign up for **Brevo** (300 emails/day
  free) or **Mailjet** (6,000/month, 200/day free). Add your domain there.
  The provider shows a few **DNS records (SPF, DKIM, and a DMARC record)**.
  Add them in Cloudflare → DNS (proxy status: **DNS only**). Send from e.g.
  `no-reply@niclashugdahl.dev`. The SMTP login/key goes in user secrets / App
  Service settings, never in the repo.
- **Receiving** (optional): Cloudflare **Email → Email Routing** is free. It
  forwards e.g. `orbit@niclashugdahl.dev` to your normal inbox. It can't
  send; Cloudflare's own sending service needs a paid Workers plan for
  arbitrary recipients.
- Only one SPF record is allowed per domain: if both Cloudflare Email Routing
  and the SMTP provider want one, merge them into a single SPF record.
