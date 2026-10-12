using cdotapp.Features.Accounts.Queries;

using cdotweb.Components.Pages;

using Infrastructure.Data;

using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using Shared.Models;
using Shared.Services;

using TwoFaNET10.Extensions;
using TwoFaNET10.Services;
using TwoFaNET10.Shared.Models;

var builder = WebApplication.CreateBuilder(args);

// ==========================================================
// 🚀 ORCHESTRATION LAYER: BUILDER STAGE (SERVICE INJECTION)
// ==========================================================

ConfigureDatabaseAndIdentity(builder);
ConfigurePasskeyAuthentication(builder);
ConfigureEmailMessagingPipeline(builder);
ConfigureStateAndHttpInfrastructure(builder);
ConfigureBlazorAndControllers(builder);

var app = builder.Build();

// ==========================================================
// 🛠️ ORCHESTRATION LAYER: PIPELINE STAGE (MIDDLEWARE CONFIG)
// ==========================================================

ConfigureDevelopmentTools(app);
ConfigureSecurityAndRouting(app);
ConfigureEndpointMappings(app);

app.Run();

// ==========================================================
// 📦 GROUPED ACTIVITIES: SERVICE CONFIGURATION FUNCTIONS
// ==========================================================

// Inside Program.cs

void ConfigureDatabaseAndIdentity(WebApplicationBuilder b)
{
    var connectionString = b.Configuration.GetConnectionString("DefaultConnection")
                           ?? throw new Exception("Missing connection string");

    var imirsConnectionString = b.Configuration.GetConnectionString("ImirsReadConnection")
                          ?? throw new Exception("Missing IMIRS read connection string");

    b.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(connectionString));

    b.Services.AddDbContext<ImirsDbContext>(options =>
            options.UseSqlServer(imirsConnectionString));

    // 1. ✨ THE BUG FIX: Register the underlying cookie authentication engine required for Sign-In operations
    b.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies(); // 👈 This explicitly sets up "Identity.Application" cookies!

    // 2. Registers your identity core system and custom providers
    b.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.Stores.MaxLengthForKeys = 256;

        // Ingest and explicitly map the custom email token provider to the pipeline dictionary
        options.Tokens.ProviderMap["CustomEmailProvider"] =
            new TokenProviderDescriptor(typeof(EmailTokenProvider<ApplicationUser>));
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

    // Wire up MediatR to scan both the Blazor and Application assemblies
    b.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(
        typeof(Program).Assembly,
        typeof(GetUsersQuery).Assembly
    ));

}


void ConfigurePasskeyAuthentication(WebApplicationBuilder b)
{
    b.Services.AddScoped<IPasskeyService, PasskeyService>();
    b.Services.AddFido2(options =>
    {
        options.ServerDomain = b.Configuration["Fido2:ServerDomain"] ?? "localhost";
        options.ServerName = b.Configuration["Fido2:ServerName"] ?? "TwoFactorAuth";
        options.Origins = b.Configuration.GetSection("Fido2:Origins").Get<HashSet<string>>() ?? [];
        options.TimestampDriftTolerance = b.Configuration.GetValue<int>("Fido2:TimestampDriftTolerance", 300000);
    });
}

void ConfigureEmailMessagingPipeline(WebApplicationBuilder b)
{
    // Bind appsettings.json dictionary attributes straight to your SmtpSettings wrapper
    b.Services.Configure<SmtpSettings>(b.Configuration.GetSection("SmtpSettings"));

    // Scoped Lambda Factory registering your concrete AWS SES delivery handler
    b.Services.AddScoped<IEmailService>(serviceProvider =>
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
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

    b.Services.AddScoped(sp => new HttpClient
    {
        BaseAddress = new Uri("https://localhost:7272/")
    });
}

void ConfigureBlazorAndControllers(WebApplicationBuilder b)
{
    b.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    b.Services.AddCascadingAuthenticationState();
    b.Services.AddScoped<AuthenticationStateProvider, ServerAuthenticationStateProvider>();

    b.Services.AddOpenApi();
    b.Services.AddEndpointsApiExplorer();
    b.Services.AddSwaggerGen();
    b.Services.AddControllers();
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
    appInstance.UseStaticFiles(); // Served early to prevent file loop blocks
    appInstance.UseRouting();

    appInstance.UseSession();
    appInstance.UseAntiforgery(); // Placed securely between routing and auth maps

    appInstance.UseAuthentication();
    appInstance.UseAuthorization();
}

// Inside Program.cs -> Near the very bottom

void ConfigureEndpointMappings(WebApplication appInstance)
{
    // Render UI Components
    appInstance.MapRazorComponents<App>()
       .AddInteractiveServerRenderMode();

    appInstance.MapAccountEndpoints();
    appInstance.MapAuthEndpoints();
    appInstance.MapPasskeyEndpoints();
}

