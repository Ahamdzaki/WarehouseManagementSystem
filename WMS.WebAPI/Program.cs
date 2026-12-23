
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using System.Text;

using WMS.Core.Identity;
using WMS.Infrastructure.DatabaseContext;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;
using WMS.Infrastructure.Repositories;
using WMS.Infrastructure.Pdf;
using WMS.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Register the Persian font used by every PDF document.
PersianPdfFonts.Register();

// Register controllers.
builder.Services.AddControllers();

// Allow the local Next.js frontend to call the API in development. Deployments
// can provide their own origins through Cors:AllowedOrigins configuration.
var allowedFrontendOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .GetChildren()
    .Select(origin => origin.Value)
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Cast<string>()
    .ToArray();

if (builder.Environment.IsDevelopment() && allowedFrontendOrigins.Length == 0)
{
    allowedFrontendOrigins = ["http://localhost:3000", "http://127.0.0.1:3000"];
}

// Sign-in attempts per client address, on top of Identity's per-account
// lockout: stops trying many accounts, or locking Admins out on purpose.
var signInPermitLimit = builder.Configuration.GetValue("RateLimiting:SignInPermitLimit", 10);
var signInWindowMinutes = builder.Configuration.GetValue("RateLimiting:SignInWindowMinutes", 5);
if (signInPermitLimit <= 0 || signInWindowMinutes <= 0)
    throw new InvalidOperationException(
        "RateLimiting:SignInPermitLimit and SignInWindowMinutes must be positive.");

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        // A sliding window does not say when a place frees up; the whole
        // window is the longest wait.
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var known)
            ? known
            : TimeSpan.FromMinutes(signInWindowMinutes);
        context.HttpContext.Response.Headers.RetryAfter =
            ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(
                System.Globalization.CultureInfo.InvariantCulture);

        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            message = "Too many sign-in attempts. Please wait a few minutes and try again."
        }, cancellationToken);
    };

    options.AddPolicy(RateLimitPolicies.SignIn, httpContext =>
        RateLimitPartition.GetSlidingWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = signInPermitLimit,
                Window = TimeSpan.FromMinutes(signInWindowMinutes),
                SegmentsPerWindow = signInWindowMinutes,
                QueueLimit = 0
            }));
});

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
{
    if (allowedFrontendOrigins.Length > 0)
    {
        policy.WithOrigins(allowedFrontendOrigins);
    }

    policy.AllowAnyHeader().AllowAnyMethod()
        // Lets the frontend read the file name of a download.
        .WithExposedHeaders("Content-Disposition");
}));

// Outside Development every deployment setting must be provided (for example
// as Azure App Settings); stop at startup with a clear message otherwise.
if (!builder.Environment.IsDevelopment())
{
    var missing = new List<string>();
    if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("DefaultConnection")))
        missing.Add("ConnectionStrings__DefaultConnection");
    if (string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Key"]))
        missing.Add("Jwt__Key");
    if (string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Issuer"]))
        missing.Add("Jwt__Issuer");
    if (string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Audience"]))
        missing.Add("Jwt__Audience");
    if (allowedFrontendOrigins.Length == 0)
        missing.Add("Cors__AllowedOrigins__0");

    if (missing.Count > 0)
        throw new InvalidOperationException(
            $"Missing required settings for the '{builder.Environment.EnvironmentName}' " +
            $"environment: {string.Join(", ", missing)}. Add them as App Settings.");

    // HMAC-SHA256 needs a key of at least 256 bits.
    if (System.Text.Encoding.UTF8.GetByteCount(builder.Configuration["Jwt:Key"]!) < 32)
        throw new InvalidOperationException(
            "The Jwt__Key setting must be at least 32 characters long.");
}

// Register EF Core and connect to SQL Server.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Register ASP.NET Core Identity.
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.User.RequireUniqueEmail = false;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;

    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Read JWT settings.
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT Key is missing.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT Issuer is missing.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT Audience is missing.");

// Configure JWT authentication.
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme =
        JwtBearerDefaults.AuthenticationScheme;

    options.DefaultChallengeScheme =
        JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        RoleClaimType = ClaimTypes.Role,

        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey)),

        ClockSkew = TimeSpan.Zero
    };

    // Check whether the user's Security Stamp is still valid.
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            string? userId = context.Principal?
                .FindFirstValue(ClaimTypes.NameIdentifier);

            string? securityStamp = context.Principal?
                .FindFirstValue("security_stamp");

            var userManager = context.HttpContext.RequestServices
                .GetRequiredService<UserManager<ApplicationUser>>();

            var user = userId == null
                ? null
                : await userManager.FindByIdAsync(userId);

            if (user == null ||
                string.IsNullOrEmpty(securityStamp) ||
                user.SecurityStamp != securityStamp ||
                await userManager.IsLockedOutAsync(user))
            {
                context.Fail("This access token is no longer valid.");
                return;
            }

            // Role claims are signed into the token. Compare them with Identity so
            // a removed or changed role cannot remain effective until token expiry.
            var tokenRoles = context.Principal!.FindAll(ClaimTypes.Role)
                .Select(claim => claim.Value)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var currentRoles = (await userManager.GetRolesAsync(user))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (!tokenRoles.SetEquals(currentRoles))
                context.Fail("The roles for this access token are no longer current.");
        }
    };
});

// All protected application endpoints require an authenticated Admin.
builder.Services.AddAuthorization(options =>
{
    var adminPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireRole("Admin")
        .Build();

    options.AddPolicy("AdminOnly", adminPolicy);
    options.DefaultPolicy = adminPolicy;
    options.FallbackPolicy = adminPolicy;
});

// Register OpenAPI documentation.
builder.Services.AddOpenApi();

// Register Swagger with JWT authentication.
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = $"{PdfLabels.CompanyName} - {PdfLabels.SystemName}",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token here."
    });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});

// Customer
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<ICustomerService, CustomerService>();

// Supplier
builder.Services.AddScoped<ISupplierRepository, SupplierRepository>();
builder.Services.AddScoped<ISupplierService, SupplierService>();

// Employee
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();

// Unit
builder.Services.AddScoped<IUnitRepository, UnitRepository>();
builder.Services.AddScoped<IUnitService, UnitService>();

// Category
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ICategoryService, CategoryService>();

// Currency
builder.Services.AddScoped<ICurrencyRepository, CurrencyRepository>();
builder.Services.AddScoped<ICurrencyService, CurrencyService>();

// Exchange Rate
builder.Services.AddScoped<IExchangeRateRepository, ExchangeRateRepository>();
builder.Services.AddScoped<IExchangeRateService, ExchangeRateService>();

// Product
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService>();

// Stock
builder.Services.AddScoped<IStockMovementRepository, StockMovementRepository>();
builder.Services.AddScoped<IStockService, StockService>();

// Sales Invoice
builder.Services.AddScoped<ISalesInvoiceRepository, SalesInvoiceRepository>();
builder.Services.AddScoped<ISalesInvoiceService, SalesInvoiceService>();

// Employee Salary
builder.Services.AddScoped<IEmployeeSalaryRepository, EmployeeSalaryRepository>();
builder.Services.AddScoped<IEmployeeSalaryService, EmployeeSalaryService>();

// Purchase Invoice
builder.Services.AddScoped<IPurchaseInvoiceRepository, PurchaseInvoiceRepository>();
builder.Services.AddScoped<IPurchaseInvoiceService, PurchaseInvoiceService>();

// Supplier Payments and Debts
builder.Services.AddScoped<ISupplierPaymentRepository, SupplierPaymentRepository>();
builder.Services.AddScoped<ISupplierPaymentService, SupplierPaymentService>();
builder.Services.AddScoped<ISupplierDebtRepository, SupplierDebtRepository>();
builder.Services.AddScoped<ISupplierDebtService, SupplierDebtService>();

// Customer Payments and Debts
builder.Services.AddScoped<ICustomerPaymentRepository, CustomerPaymentRepository>();
builder.Services.AddScoped<ICustomerPaymentService, CustomerPaymentService>();
builder.Services.AddScoped<ICustomerDebtRepository, CustomerDebtRepository>();
builder.Services.AddScoped<ICustomerDebtService, CustomerDebtService>();

// Dashboard
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IDashboardService, DashboardService>();

// Identity-backed administrator provisioning
builder.Services.AddScoped<IAdminAccountService, AdminAccountService>();

// GET /health answers 200 "Healthy" for Azure's health check; it reveals nothing else.
builder.Services.AddHealthChecks();

// Build application.
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI(options => options.DocumentTitle = PdfLabels.CompanyName);
}

// Browsers keep using HTTPS for the deployed site.
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Redirect HTTP requests to HTTPS.
app.UseHttpsRedirection();

app.UseRouting();
app.UseCors("Frontend");
// After CORS, so a refused attempt still reaches the page as a readable 429.
app.UseRateLimiter();

// Authentication must come before authorization.
app.UseAuthentication();
app.UseAuthorization();

// Map controller routes.
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

// Start application.
app.Run();

// Named rate-limit policies, shared by Program and the controllers.
public static class RateLimitPolicies
{
    public const string SignIn = "SignIn";
}
