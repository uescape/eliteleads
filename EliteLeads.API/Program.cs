using System.IO.Compression;
using System.Text;
using EliteLeads.API.BackgroundServices;
using EliteLeads.API.BackgroundServices.Jobs;
using Hangfire;
using Hangfire.SqlServer;
using EliteLeads.API.Middleware;
using EliteLeads.Application.Interfaces;
using EliteLeads.Application.Services;
using EliteLeads.Common.Models;
using EliteLeads.Common.Utilities;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using EliteLeads.Domain.Interfaces.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// ── Database ──────────────────────────────────────────────────────────────
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// Append connection pooling parameters if not already present
var pooledConnectionString = connectionString.Contains("Max Pool Size", StringComparison.OrdinalIgnoreCase)
    ? connectionString
    : connectionString.TrimEnd(';') + ";Pooling=true;Min Pool Size=10;Max Pool Size=128;";

builder.Services.AddDbContext<EliteLeadsDbContext>(options =>
    options.UseSqlServer(pooledConnectionString,
        b => b.MigrationsAssembly("EliteLeads.API")));

// ── Hangfire ──────────────────────────────────────────────────────────────
builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        new SqlServerStorageOptions
        {
            CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
            SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
            QueuePollInterval = TimeSpan.Zero,
            UseRecommendedIsolationLevel = true,
            DisableGlobalLocks = true
        }));

builder.Services.AddHangfireServer(options =>
{
    options.WorkerCount = Environment.ProcessorCount;
    options.Queues = new[] { "default" };
});

// ── Identity ──────────────────────────────────────────────────────────────
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = true;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<EliteLeadsDbContext>()
.AddDefaultTokenProviders();

// ── JWT Authentication ────────────────────────────────────────────────────
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()
    ?? throw new InvalidOperationException("JwtSettings not configured.");

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));

// ── Encryption Service ────────────────────────────────────────────────────
var encryptionKey = builder.Configuration["Encryption:CredentialEncryptionKey"]
    ?? throw new InvalidOperationException("Encryption key 'Encryption:CredentialEncryptionKey' not configured.");
builder.Services.AddSingleton<IEncryptionService>(new EncryptionService(encryptionKey));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings.Issuer,
        ValidAudience = jwtSettings.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
        ClockSkew = TimeSpan.Zero
    };
});

// Authorization with auto-registered permission policies
builder.Services.AddAuthorization(options =>
{
    foreach (var permission in EliteLeads.Common.Permissions.All())
    {
        options.AddPolicy(permission, policy =>
            policy.Requirements.Add(new EliteLeads.API.Authorization.PermissionRequirement(permission)));
    }
});
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler,
    EliteLeads.API.Authorization.PermissionAuthorizationHandler>();
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();

// ── Response Compression ─────────────────────────────────────────────────
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<GzipCompressionProvider>();
    options.Providers.Add<BrotliCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
        new[] { "application/json" });
});
builder.Services.Configure<GzipCompressionProviderOptions>(options =>
    options.Level = CompressionLevel.Fastest);
builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
    options.Level = CompressionLevel.Fastest);

// ── Repositories ──────────────────────────────────────────────────────
// Repository<T> and LeadRepository are in global namespace (Infrastructure)
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<ILeadRepository, LeadRepository>();

// ── Application Services ──────────────────────────────────────────────────
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ILeadService, LeadService>();
builder.Services.AddScoped<ICompanyService, CompanyService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<ILookupService, LookupService>();
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<IPlanResolverService, PlanResolverService>();
builder.Services.AddScoped<IPlanEnforcementService, PlanEnforcementService>();
builder.Services.AddScoped<ILeadWorkflowService, LeadWorkflowService>();
builder.Services.AddScoped<IDataMaskingService, DataMaskingService>();
builder.Services.AddScoped<IMarketplaceService, MarketplaceService>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IAgencyDashboardService, AgencyDashboardService>();
builder.Services.AddScoped<ISuperAdminService, SuperAdminService>();
builder.Services.AddScoped<ISubscriptionPlanService, SubscriptionPlanService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IInsightsService, InsightsService>();
builder.Services.AddScoped<IApiKeyService, ApiKeyService>();
builder.Services.AddScoped<IOutboundCredentialService, OutboundCredentialService>();
builder.Services.AddScoped<IWebhookService, WebhookService>();
builder.Services.AddScoped<IWebhookLogService, WebhookLogService>();
builder.Services.AddScoped<ISourceMappingService, SourceMappingService>();
builder.Services.AddScoped<IImportService, ImportService>();
builder.Services.AddScoped<IImportJobService, ImportJobService>();
builder.Services.AddScoped<IDuplicateDetectionService, DuplicateDetectionService>();
builder.Services.AddScoped<IBackgroundJobService, HangfireBackgroundJobService>();
builder.Services.AddScoped<ILeadsApiService, LeadsApiService>();
builder.Services.AddScoped<IApiKeyAuditService, ApiKeyAuditService>();
builder.Services.AddScoped<IWebhookSignatureService, WebhookSignatureService>();
builder.Services.AddScoped<IWebhookEventService, WebhookEventService>();
builder.Services.AddScoped<IContactSubmissionService, ContactSubmissionService>();
builder.Services.AddScoped<ISubscriptionRequestService, SubscriptionRequestService>();

// ── Phase G Week 3 Services ───────────────────────────────────────────────
// Singleton: MetricsService accumulates data across the process lifetime
builder.Services.AddSingleton<IMetricsService, MetricsService>();
// Singleton: ICacheService wraps the shared IMemoryCache
builder.Services.AddSingleton<ICacheService, MemoryCacheService>();
builder.Services.AddScoped<ISourceDetectionService, SourceDetectionService>();
builder.Services.AddScoped<ILeadTaggingService, LeadTaggingService>();
builder.Services.AddScoped<ILeadTagService, LeadTagService>();
builder.Services.AddScoped<INotificationService, NotificationService>();

// ── Hangfire Jobs ─────────────────────────────────────────────────────────
builder.Services.AddTransient<NotificationCleanupJob>();

// ── Controllers & Swagger ─────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.AddHostedService<QuotaResetService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "EliteLeads API",
        Version = "v1",
        Description = "Lead Management System API"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ── Rate Limiting (auth endpoints) ───────────────────────────────────────
builder.Services.AddRateLimiter(options =>
{
    // 10 auth attempts per minute per IP — prevents credential stuffing
    options.AddFixedWindowLimiter("auth", limiterOptions =>
    {
        limiterOptions.PermitLimit = 10;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, _) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsync(
            """{"success":false,"data":null,"message":"Too many requests. Please try again later."}""");
    };
});

// ── CORS ──────────────────────────────────────────────────────────────────
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:4200", "http://localhost:4201"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

// ── Middleware Pipeline ───────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "EliteLeads API v1"));
}

// ── Performance & Observability ───────────────────────────────────────────
app.UseResponseCompression();
app.UseMiddleware<RequestTimingMiddleware>();
app.UseMiddleware<ApiKeyRateLimitingMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();

// ── Hangfire Dashboard (admin-only in production) ─────────────────────────
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    // In a real deployment replace with a proper role-based authorization filter.
    // LocalRequestsOnlyAuthorizationFilter restricts access to localhost requests.
    Authorization = new[] { new Hangfire.Dashboard.LocalRequestsOnlyAuthorizationFilter() }
});

// ── Recurring jobs ────────────────────────────────────────────────────────
RecurringJob.AddOrUpdate<IWebhookEventService>(
    "process-pending-webhooks",
    svc => svc.ProcessPendingEventsAsync(50),
    "*/30 * * * * *");   // every 30 seconds (second-precision Cron)

RecurringJob.AddOrUpdate<NotificationCleanupJob>(
    "notification-cleanup",
    job => job.RunAsync(),
    Cron.Daily);

// Note: Individual import jobs are enqueued on demand via IBackgroundJobService.EnqueueImport.
// No recurring scan needed — Hangfire processes the queue automatically.
app.UseHttpsRedirection();
app.UseCors("AllowFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ── Seed Data ────────────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await SeedData.EnsureSeedDataAsync(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

app.Run();
