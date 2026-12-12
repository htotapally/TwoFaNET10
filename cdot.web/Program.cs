using cdotweb.Common.Security;
using cdotweb.Components.Pages;
using cdotweb.Endpoints;
using cdotweb.Infrastructure;
using cdotweb.Security;
using cdotweb.Services;
using cdotweb.Services.Security;

using Infrastructure;
using Infrastructure.Data;

using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using Shared.Models;
using Shared.Services.Api;
using Shared.Services.Api.Security;
using Shared.Services.Impl;

using TwoFaNET10.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// ==========================================================
// 🚀 ORCHESTRATION LAYER: BUILDER STAGE (SERVICE INJECTION)
// ==========================================================

ConfigureDatabaseAndIdentity(builder);
ConfigurePasskeyAuthentication(builder);
ConfigureCorsPolicies(builder);
ConfigureEmailMessagingPipeline(builder);
ConfigureStateAndHttpInfrastructure(builder);
ConfigureBlazorAndControllers(builder);
ConfigureAuthorizationPolicies(builder);

var app = builder.Build();

// ==========================================================
// 🛠️ ORCHESTRATION LAYER: PIPELINE STAGE (MIDDLEWARE CONFIG)
// ==========================================================

ConfigureDevelopmentTools(app);
ConfigureSecurityAndRouting(app);
ConfigureEndpointMappings(app);

app.UseMiddleware<cdotweb.Infrastructure.Mcp.McpApiKeyMiddleware>();

app.MapMcpDynamicRoutes();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();

// ==========================================================
// 📦 GROUPED ACTIVITIES: SERVICE CONFIGURATION FUNCTIONS
// ==========================================================

void ConfigureDatabaseAndIdentity(WebApplicationBuilder b)
{
    b.Services.AddInfrastructureServices(b.Configuration);

    b.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies(options =>
    {
        options.ApplicationCookie.Configure(cookieOptions =>
        {
            cookieOptions.LoginPath = "/login";
            cookieOptions.AccessDeniedPath = "/access-denied";
        });
    });

    b.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.Stores.MaxLengthForKeys = 256;
        options.Tokens.ProviderMap["CustomEmailProvider"] =
            new TokenProviderDescriptor(typeof(EmailTokenProvider<ApplicationUser>));
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<SecurityDbContext>()
    .AddClaimsPrincipalFactory<UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

    /*
    b.Services.AddMediatR(cfg =>
    {
        cfg.RegisterServicesFromAssemblies(
            typeof(Program).Assembly,
            typeof(GetUsersQuery).Assembly
        );
        // cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
    });
    */

    b.Services.Configure<Shared.Models.ApplicationUiSettings>(
        b.Configuration.GetSection("ApplicationUiSettings")
    );

    var securityConnectionString = b.Configuration.GetConnectionString("SecurityConnection")
        ?? throw new InvalidOperationException("Missing security connection string");

    b.Services.AddDbContext<SecurityDbContext>(options =>
        options.UseSqlServer(securityConnectionString));


    // =========================================================================
    // 🛡️ BLAZOR CONCURRENCY OVERRIDE FOR IMirsDbContext
    // =========================================================================
    // This intercepts the Scoped registration from AddInfrastructureServices and 
    // forces it to evaluate as Transient, completely isolating parallel MediatR queries!
    b.Services.AddTransient<ImirsDbContext>(provider =>
    {
        // Resolves your underlying DbContext configuration factory layout
        var options = provider.GetRequiredService<Microsoft.EntityFrameworkCore.DbContextOptions<ImirsDbContext>>();
        return new ImirsDbContext(options);
    });
}

void ConfigurePasskeyAuthentication(WebApplicationBuilder b)
{
    b.Services.AddScoped<IPasskeyService, PasskeyService>();
    b.Services.AddFido2(options =>
    {
        options.ServerDomain = "localhost";
        options.ServerName = "TwoFaNET10"; // 🚀 Fixed to match your exact JSON string!
        options.Origins = new HashSet<string> { "https://localhost:7272" }; // 🚀 Direct port assignment!
        options.TimestampDriftTolerance = b.Configuration.GetValue<int>("Fido2:TimestampDriftTolerance", 300000);
    });
}

void ConfigureEmailMessagingPipeline(WebApplicationBuilder b)
{
    b.Services.Configure<SmtpSettings>(b.Configuration.GetSection("SmtpSettings"));

    b.Services.AddScoped<IEmailService>(serviceProvider =>
    {
        var smtpSettings = serviceProvider.GetRequiredService<IOptions<SmtpSettings>>().Value;

        string sesHost = smtpSettings.Host ?? "://amazonaws.com";
        string sesUsername = smtpSettings.UserName;
        string sesPassword = smtpSettings.Password;
        int sesPort = smtpSettings.Port;
        string sesFrom = smtpSettings.From;

        return new SesEmailService(
            host: sesHost,
            port: sesPort,
            from: sesFrom,
            username: sesUsername,
            password: sesPassword
        );
    });
}

void ConfigureStateAndHttpInfrastructure(WebApplicationBuilder b)
{
    b.Services.AddDistributedMemoryCache();
    b.Services.AddSession();
    b.Services.AddHttpContextAccessor();
    b.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();

    // 🌟 FIXED: Automatically forwards active authentication cookies during background API transactions
    b.Services.AddScoped(sp =>
    {
        var httpContextAccessor = sp.GetRequiredService<IHttpContextAccessor>();
        var handler = new HttpClientHandler();

        // Catch the active browser request cookies
        var context = httpContextAccessor.HttpContext;
        if (context != null && context.Request.Cookies.Count > 0)
        {
            handler.UseCookies = true;

            // Extract the standard .AspNetCore.Identity.Application cookie
            foreach (var cookie in context.Request.Cookies)
            {
                if (cookie.Key.StartsWith(".AspNetCore.", StringComparison.OrdinalIgnoreCase))
                {
                    handler.CookieContainer.Add(
                        new Uri("https://localhost:7272/"),
                        new System.Net.Cookie(cookie.Key, Uri.EscapeDataString(cookie.Value))
                    );
                }
            }
        }

        return new HttpClient(handler)
        {
            BaseAddress = new Uri("https://localhost:7272/")
        };
    });
}


void ConfigureBlazorAndControllers(WebApplicationBuilder b)
{
    b.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    b.Services.AddCascadingAuthenticationState();
    b.Services.AddScoped<AuthenticationStateProvider, ServerAuthenticationStateProvider>();
    b.Services.AddScoped<IUserService, UserService>();
    b.Services.AddScoped<IAccountService, AccountService>();
    b.Services.AddScoped<ICompanyService, CompanyService>();

    b.Services.AddOpenApi();
    b.Services.AddEndpointsApiExplorer();
    b.Services.AddSwaggerGen();
    // b.Services.AddControllers();

    b.Services.AddSingleton<cdotweb.Infrastructure.Mcp.McpRegistry>();
}

void ConfigureAuthorizationPolicies(WebApplicationBuilder b)
{
    b.Configuration.AddJsonFile("authorizationpolicies.json", optional: false, reloadOnChange: true);
    b.Services.AddDecoupledApplicationPolicies(b.Configuration);

    // Load the dynamic navigation array structure
    b.Configuration.AddJsonFile("navigationmenu.json", optional: false, reloadOnChange: true);

    // FIX: Removed duplicate navigation service injection
    b.Services.AddSingleton<NavigationService>();
    b.Services.AddSingleton<AuthorizationMappingService>();

    b.Services.AddRazorPages(options =>
    {
        options.Conventions.AddFolderApplicationModelConvention("/", model => { });
    });
}

// ==========================================================
// 📦 GROUPED ACTIVITIES: MIDDLEWARE ROUTING FUNCTIONS
// ==========================================================

void ConfigureDevelopmentTools(WebApplication appInstance)
{
    if (appInstance.Environment.IsDevelopment())
    {
        appInstance.MapOpenApi();
        appInstance.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "v1");
        });
    }
}

void ConfigureSecurityAndRouting(WebApplication appInstance)
{
    appInstance.UseHttpsRedirection();
    appInstance.UseStaticFiles();
    appInstance.UseRouting();

    appInstance.UseSession();
    appInstance.UseAntiforgery();

    // Middleware ordering: Security gates MUST precede route matching execution loops
    appInstance.UseCors("PasskeyApiPolicy");
    appInstance.UseAuthentication();
    appInstance.UseAuthorization();

    appInstance.UseMiddleware<CustomAuthorizationMiddleware>();

    // FIX: appInstance.MapUserEndpoints() and the duplicate apiGroups have been completely removed from here!
}



void ConfigureEndpointMappings(WebApplication appInstance)
{
    var routeMapper = appInstance.Services.GetRequiredService<AuthorizationMappingService>();

    appInstance.MapRazorComponents<App>()
       .AddInteractiveServerRenderMode();

    appInstance.MapAuthenticationEndpoints();
    appInstance.MapPasskeyEndpoints();
    appInstance.MapUserEndpoints();
    appInstance.MapTimeEntryEndpoints();
    appInstance.MapCompanyRoutes();
    appInstance.MapReportsExportRoute();
    appInstance.MapMcpRoutes();
    // appInstance.MapMcpDynamicRoutes();
}

void ConfigureCorsPolicies(WebApplicationBuilder b)
{
    b.Services.AddCors(options =>
    {
        options.AddPolicy("PasskeyApiPolicy", policy =>
        {
            // Pulls ["https://localhost:7272"] from your appsettings section
            var origins = b.Configuration.GetSection("Fido2:Origins").Get<string[]>() ?? Array.Empty<string>();

            policy.WithOrigins(origins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials(); // 🌟 CRITICAL: Allows external applications to receive authentication cookies/tokens
        });
    });
}