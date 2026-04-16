using System.Text;
using EliteLeads.API.BackgroundServices;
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
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ── Database ──────────────────────────────────────────────────────────────
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<EliteLeadsDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
        b => b.MigrationsAssembly("EliteLeads.API")));

// ── Identity ──────────────────────────────────────────────────────────────
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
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
builder.Services.Configure<TokenBudgetSettings>(builder.Configuration.GetSection("TokenBudget"));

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

// ── Claude API Configuration ──────────────────────────────────────────────
var claudeSettings = new ClaudeApiSettings
{
    ApiKey = builder.Configuration["Claude:ApiKey"] ?? throw new InvalidOperationException("Claude API key not configured"),
    Model = builder.Configuration["Claude:Model"] ?? "claude-3-5-sonnet-20241022",
    MaxTokensPerRequest = int.Parse(builder.Configuration["Claude:MaxTokensPerRequest"] ?? "4000"),
    MaxRetriesPerRequest = int.Parse(builder.Configuration["Claude:MaxRetriesPerRequest"] ?? "2"),
    PromptCachingEnabled = bool.Parse(builder.Configuration["Claude:PromptCachingEnabled"] ?? "true")
};

builder.Services.AddSingleton(claudeSettings);
builder.Services.AddSingleton<IClaudeApiClientService, ClaudeApiClientService>();

// ── Token Budget Service ──────────────────────────────────────────────────
builder.Services.AddSingleton<ITokenBudgetService, TokenBudgetService>();

// ── Repositories ──────────────────────────────────────────────────────────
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
builder.Services.AddScoped<IDataIntegrationService, DataIntegrationService>();
builder.Services.AddScoped<IApiKeyService, ApiKeyService>();
builder.Services.AddScoped<IOutboundCredentialService, OutboundCredentialService>();
builder.Services.AddScoped<ISourceMappingService, SourceMappingService>();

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

// ── CORS ──────────────────────────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularDev", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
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

app.UseMiddleware<ExceptionMiddleware>();
app.UseHttpsRedirection();
app.UseCors("AllowAngularDev");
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
