# Deploying the WMS to Azure

Backend → Azure App Service · Database → Azure SQL Database · Frontend → Vercel.

The examples below are placeholders. Never put real values in this file or in
`appsettings*.json`; set them only in the Azure and Vercel portals.

## 1. Azure App Service (backend)

**Recommended:** App Service on **Windows**, .NET 10 runtime stack.

- PDF generation (QuestPDF) and Excel export were verified from a Release
  publish on Windows. The publish output also contains the Linux native
  libraries, but Linux was not tested.
- On Windows, HTTPS from Azure's front end reaches the app correctly with no
  extra setting. On Linux you must also add
  `ASPNETCORE_FORWARDEDHEADERS_ENABLED = true` (see the table).

**Configuration → Application settings:**

| Name | Example value | Required |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` | Yes (this is also the default) |
| `Jwt__Key` | a random string of **at least 32 characters** | Yes — keep it secret |
| `Jwt__Issuer` | `WMS.WebAPI` | Already in `appsettings.json`; set only to change it |
| `Jwt__Audience` | `WMS.NextJS` | Already in `appsettings.json`; set only to change it |
| `Cors__AllowedOrigins__0` | `https://your-app.vercel.app` | Yes — the exact frontend address, no trailing `/` |
| `Cors__AllowedOrigins__1` | `https://www.your-domain.com` | Only if you have a second address |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` | Only on a **Linux** App Service |

**Configuration → Connection strings:**

| Name | Example value | Type |
|---|---|---|
| `DefaultConnection` | `Server=tcp:<server>.database.windows.net,1433;Initial Catalog=<db>;User ID=<user>;Password=<password>;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;` | SQLAzure |

(Setting it as an application setting named `ConnectionStrings__DefaultConnection`
works too.)

If a required setting is missing, the app stops at startup and the log
(*Log stream*) names it, for example:
`Missing required settings for the 'Production' environment: Jwt__Key, Cors__AllowedOrigins__0.`

**Other App Service settings:**

- **HTTPS Only:** On.
- **Health check path:** `/health` (it returns `200 Healthy` and nothing else).
- **Time zone:** leave the server on UTC. The app computes Kabul dates itself.

## 2. Azure SQL Database

1. In the Azure SQL server's **Networking**, allow your own IP address.
2. From your PC, in `backend/WarehouseManagementSystem`:

   ```powershell
   dotnet ef database update --project WMS.Infrastructure --startup-project WMS.WebAPI --connection "<the Azure SQL connection string>"
   ```

   Backup option: run `deploy/migrations.sql` in the Azure portal's *Query
   editor* or in SQL Server Management Studio. It is idempotent: it only
   applies migrations the database does not have yet. Regenerate it after new
   migrations with:

   ```powershell
   dotnet ef migrations script --idempotent --no-transactions -o deploy/migrations.sql --project WMS.Infrastructure --startup-project WMS.WebAPI
   ```

3. Under **Networking**, also enable *Allow Azure services and resources to
   access this server*, so the App Service can connect.

## 3. Vercel (frontend)

**Settings → Environment Variables:**

| Name | Example value | Environments |
|---|---|---|
| `NEXT_PUBLIC_API_BASE_URL` | `https://<your-api>.azurewebsites.net/api` | Production (and Preview if used) |

The value is built into the site, so **redeploy after changing it**. A Vercel
build without it stops with:
`Set NEXT_PUBLIC_API_BASE_URL (for example https://<api>.azurewebsites.net/api) before building.`

After the first Vercel deployment, put its address in the App Service setting
`Cors__AllowedOrigins__0` and restart the App Service.

## 4. After the first deployment

- **Create the first Admin immediately** at `https://<frontend>/signup`. Until
  the first Admin exists, anyone who finds that page can create it; after that
  it is closed for good.
- Add an exchange rate (USD → AFN) before creating invoices.
- Check `https://<your-api>.azurewebsites.net/health` returns `Healthy`.
