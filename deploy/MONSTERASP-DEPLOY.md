# Deploying the WMS to MonsterASP.NET

Backend API + SQL Server database → **MonsterASP.NET free plan** (Windows IIS,
.NET 10, MSSQL, `*.runasp.net` subdomain, 256 MB RAM) · Frontend → **Vercel**.

Every value below is a placeholder. Put real values only in the MonsterASP
control panel and in Vercel. Never put them in `appsettings*.json`, in this
file, or in any committed file.

---

## 0. Before you start

In the MonsterASP control panel:

1. Create a **website**. Note its address, for example `https://<site>.runasp.net`.
2. Turn on **HTTPS/SSL** for the site. The frontend on Vercel uses HTTPS, and
   browsers block calls from an HTTPS page to an HTTP API.
3. Create an **MS SQL database**. Note the server, database name, user and
   password shown there, and turn on **remote access** for it so you can create
   the tables from your PC (step 3).

---

## 1. Settings (environment variables)

Add these in the control panel's environment-variable settings for the website
(an IIS site setting). Names use a double underscore `__`.

| Name | Example value | Required |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` | Yes (it is also the default) |
| `ConnectionStrings__DefaultConnection` | `Server=<db-server>;Database=<db-name>;User Id=<db-user>;Password=<db-password>;Encrypt=True;TrustServerCertificate=True;` | Yes — copy the connection string from the control panel |
| `Jwt__Key` | a random string of **at least 32 characters** (see below) | Yes — keep it secret |
| `Jwt__Issuer` | `WMS.WebAPI` | No — already in `appsettings.json` |
| `Jwt__Audience` | `WMS.NextJS` | No — already in `appsettings.json` |
| `Cors__AllowedOrigins__0` | `https://<your-app>.vercel.app` | Yes — the exact frontend address, no trailing `/` |
| `Cors__AllowedOrigins__1` | `https://www.<your-domain>` | Only if there is a second frontend address |
| `DOTNET_gcServer` | `0` | **Recommended** on the 256 MB plan (see section 8) |

**Generating `Jwt__Key`** (Windows PowerShell, on your PC):

```powershell
$b = New-Object byte[] 48
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b)
[Convert]::ToBase64String($b)
```

This prints 64 random characters. Paste them only into the control panel.
Changing the key later signs everyone out.

If a required setting is missing, the API does not start and the error names
it, for example:
`Missing required settings for the 'Production' environment: Jwt__Key, Cors__AllowedOrigins__0.`
A key shorter than 32 characters is refused at startup.

> **If the control panel has no environment-variable setting:** add them to the
> `web.config` **on the server** (control-panel File Manager), inside the
> `<aspNetCore …>` element:
>
> ```xml
> <aspNetCore processPath=".\WMS.WebAPI.exe" … hostingModel="inprocess">
>   <environmentVariables>
>     <environmentVariable name="Jwt__Key" value="…" />
>   </environmentVariables>
> </aspNetCore>
> ```
>
> Never commit that file. Every publish replaces `web.config`, so put the
> variables back after each publish.

---

## 2. Publish the backend

### Option A — Visual Studio (Web Deploy)

1. In the control panel, open the website's **deploy** settings and download
   the **Web Deploy publish profile** (`.publishsettings`). It contains a
   password: keep it outside the repository. `.gitignore` already ignores
   `*.publishsettings` and `*.pubxml`.
2. In Visual Studio, right-click **WMS.WebAPI** → **Publish** → **Add a publish
   profile** → **Import Profile** → choose the downloaded file.
3. In the profile settings choose **Configuration: Release**, **Target
   framework: net10.0**, **Deployment mode: Framework-dependent**, **Target
   runtime: win-x64**.
4. Click **Publish**.

### Option B — command line + FTP

From `backend/WarehouseManagementSystem`:

```powershell
dotnet publish WMS.WebAPI -c Release -r win-x64 --self-contained false -o publish
```

Upload **everything inside** `publish/` to the website's root folder (often
`wwwroot`) with the FTP details from the control panel (FileZilla or WinSCP).
Delete the local `publish/` folder afterwards. It is build output and must not
be committed.

If upload fails with "file in use", stop the site in the control panel (or
upload an `app_offline.htm` file first), upload, then start it again and
delete `app_offline.htm`.

### Check the publish output

These must be present in the folder you upload:

| File | Why |
|---|---|
| `web.config` | Tells IIS to run the app (`AspNetCoreModuleV2`, `hostingModel="inprocess"`) |
| `WMS.WebAPI.exe`, `WMS.WebAPI.dll` | The API |
| `Pdf/Fonts/Vazirmatn-Regular.ttf`, `Pdf/Fonts/Vazirmatn-Bold.ttf` | Dari text in PDFs |
| `questpdf_skia.dll`, `questpdf_qpdf.dll` | QuestPDF's Windows native libraries. With `-r win-x64` they sit next to `WMS.WebAPI.dll`; without `-r` they are under `runtimes/win-x64/native/` |

With `-r win-x64`, all of these were confirmed in a local Release publish.

---

## 3. Create the tables

Use **one** of these. Both apply all 19 migrations, up to
`20261202172545_InvoiceLineCurrencies`.

**A. From your PC with EF Core** (in `backend/WarehouseManagementSystem`; stop
your local `dotnet run` first, because the build needs `bin/Debug`):

```powershell
dotnet ef database update --project WMS.Infrastructure --startup-project WMS.WebAPI --connection "<the MonsterASP connection string>"
```

Type the connection string only in your terminal. Don't save it in a file or
script.

**B. Run the SQL script.** Open `deploy/migrations.sql` in SQL Server Management
Studio (connected to the MonsterASP database) or in the control panel's SQL
tool, and run it. The script is idempotent: it only applies migrations the
database does not have yet, so it is safe to run again. After adding new
migrations, regenerate it with:

```powershell
dotnet ef migrations script --idempotent --no-transactions -o deploy/migrations.sql --project WMS.Infrastructure --startup-project WMS.WebAPI
```

Then put these three lines back at the very top of the file:

```sql
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO
```

Keep `--no-transactions`. Without it, a migration's column change and its data
update end up in one SQL batch, and on an empty database the import fails
with `Invalid column name 'PaymentStatus'` / `'ExchangeRate'`.

---

## 4. Verify the API

| Request | Expected |
|---|---|
| `GET https://<site>.runasp.net/health` | `200` with the body `Healthy` |
| `GET https://<site>.runasp.net/api/Products` (not signed in) | `401` |
| `GET https://<site>.runasp.net/swagger` | Not available in Production (that's correct) |

```powershell
curl.exe -i https://<site>.runasp.net/health
curl.exe -i https://<site>.runasp.net/api/Products
```

If you get **HTTP 500.30 / "failed to start"**, a setting is usually missing.
To see the reason, temporarily set `stdoutLogEnabled="true"` in the server's
`web.config`, reload the site, read `logs/stdout_*.log`, then set it back to
`false` and delete the log. Error logs can contain sensitive details.

---

## 5. Vercel (frontend)

1. Import the frontend repository into Vercel.
   - **Root Directory:** `front-end` if the repository contains the whole
     `WMS` folder. If you push the `front-end` repository on its own (it is a
     separate Git repository), leave Root Directory as the repository root.
   - Framework preset: **Next.js** (detected automatically).
2. **Settings → Environment Variables:**

   | Name | Example value | Environments |
   |---|---|---|
   | `NEXT_PUBLIC_API_BASE_URL` | `https://<site>.runasp.net/api` | Production (and Preview if you use it) |

   The value is built into the site, so **redeploy after changing it**. A
   Vercel build without it stops with
   `Set NEXT_PUBLIC_API_BASE_URL … before building.`
3. After the first deployment, put the Vercel address in the MonsterASP
   setting `Cors__AllowedOrigins__0` (exactly, no trailing `/`) and restart the
   site.

---

## 6. Right after the first deployment

1. **Create the first Admin immediately** at `https://<your-app>.vercel.app/signup`.
   Until the first Admin exists, anyone who finds that page can create it.
2. **Public signup then closes for good, so there is nothing to turn off.**
   The API allows the sign-up only while no Admin exists. After that,
   `POST /api/Auth/register` answers `409 Conflict`, and new Admins can only be
   created by a signed-in Admin. To check, call the register endpoint again:
   it must return 409.
3. Add the **USD → AFN exchange rate** before creating invoices.

---

## 7. Database backups (manual — the free plan has none)

Take a backup at least weekly and before every deployment that includes a new
migration:

- **SSMS → right-click the database → Tasks → Export Data-tier Application…**
  This saves a `.bacpac` file (tables + data) that you can import into
  LocalDB or any SQL Server with *Import Data-tier Application*. This is the
  recommended method.
- Or **Tasks → Generate Scripts…** with *Types of data to script: Schema and
  data*. This produces a `.sql` file. It's fine for a small database but slow
  for a large one.
- If the control panel has a **Backup** button for the database, you can use
  that too, but download the file. A backup kept only on the host is lost
  with the account.

Store backups outside the repository. They contain all business data.

---

## 8. Hosting notes for the 256 MB plan

- **Memory.** A local measurement of the Release build (Windows, Production):
  about 75 MB after start. After 30 PDFs, 30 Excel exports and 8 simultaneous
  PDFs, the default Server GC reached about **250 MB**, but with
  `DOTNET_gcServer=0` it stayed at about **205 MB**. Set
  `DOTNET_gcServer=0` so the app stays under the plan's limit. If IIS still
  recycles the app for memory, you can also try `DOTNET_GCHeapHardLimit` =
  `0x9000000` (a 144 MB managed heap). That setting was not tested; check that
  PDFs and Excel exports still work after adding it.
- **Time zone:** nothing to set. The app computes Kabul dates (UTC+4:30)
  itself from UTC.
- **HTTPS:** IIS passes the HTTPS scheme to the app directly. No
  forwarded-headers setting is needed.
- **File system:** the app only *reads* its own folder (the PDF fonts). It
  writes no files and needs no write permission.
- **No e-mail:** the app does not send e-mail, so the plan's lack of e-mail
  doesn't matter.
- A log line saying data-protection keys are not persisted may appear. It
  does not affect sign-in (JWT). The keys are only used by Identity's one-time
  security tokens, which this app does not send to users.
