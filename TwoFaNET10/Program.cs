using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TwoFaNET10.Components.Pages;
using TwoFaNET10.Data;
using TwoFaNET10.Models;
using TwoFaNET10.Services;
using TwoFaNET10.Extensions;
using Shared.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? throw new Exception("Missing connection string");

// 1. Database & ASP.NET Core Identity Configuration
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.Stores.MaxLengthForKeys = 256;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddSignInManager();

// Explicitly register token support tailored to custom ApplicationUser rows
builder.Services.AddIdentityCore<ApplicationUser>(options => { })
    .AddDefaultTokenProviders();

// 2. Fido2 / Passkey Services Setup
builder.Services.AddScoped<IPasskeyService, PasskeyService>();
builder.Services.AddFido2(options =>
{
    options.ServerDomain = builder.Configuration["Fido2:ServerDomain"] ?? "localhost";
    options.ServerName = builder.Configuration["Fido2:ServerName"] ?? "TwoFactorAuth";
    options.Origins = builder.Configuration.GetSection("Fido2:Origins").Get<HashSet<string>>() ?? [];
    options.TimestampDriftTolerance = builder.Configuration.GetValue<int>("Fido2:TimestampDriftTolerance", 300000);
});

// Inside Program.cs


// Inside Program.cs

// Inside Program.cs

// Inside Program.cs

builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    // ✨ FIX: We omit the broken shortcut variable line entirely!
    // Simply map your custom descriptor string key straight into the internal dictionary:
    options.Tokens.ProviderMap["CustomEmailProvider"] =
        new Microsoft.AspNetCore.Identity.TokenProviderDescriptor(typeof(Microsoft.AspNetCore.Identity.EmailTokenProvider<ApplicationUser>));
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Tells MediatR to scan the assembly compiling your Program file for execution slices
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

/*
// 2. Register your user identity core and standard default layouts
builder.Services.AddIdentityCore<ApplicationUser>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// 1. Explicitly configure your Identity options schema parameters
builder.Services.Configure(options =>
{
    // Configure your programmatically injected string key name
    options.Tokens.EmailTwoFactorTokenProvider = "CustomEmailProvider";
});
// 3. Bind your custom string descriptor to the Identity Core Token Provider Map
builder.Services.Configure(options =>
{
    options.Tokens.ProviderMap["CustomEmailProvider"] =
        new TokenProviderDescriptor(typeof(EmailTokenProvider<ApplicationUser>));
});
*/

// 4. Bind appsettings.json dictionary attributes straight to your SmtpSettings wrapper
builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("SmtpSettings"));

// 5. Cleaned Scoped Lambda Factory registering your concrete SES delivery handler
builder.Services.AddScoped<IEmailService>(serviceProvider =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var smtpSettings = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<SmtpSettings>>().Value;

    // 🌟 FIX: Updated fallback address to use a valid AWS SES endpoint format
    string sesHost = configuration["SES_SMTP_host"] ?? "email-smtp.us-east-1.amazonaws.com";
    string sesUsername = smtpSettings.UserName;
    string sesPassword = smtpSettings.Password;

    return new SesEmailService(
        host: sesHost,
        port: 587,
        username: sesUsername,
        password: sesPassword
    );
});


// 3. Documentation Tools & Controllers
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();

// 4. Session & HTTP Context State
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddHttpContextAccessor();

// 5. Core Blazor Interactivity & Cookie Sync Mechanics
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, ServerAuthenticationStateProvider>();

builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri("https://localhost:7272/")
});

var app = builder.Build();

// ==========================================
// 🔄 PIPELINE EXECUTION MIDDLEWARE ORDER
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "v1");
    });
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // Served early to prevent file loop blocks
app.UseRouting();

app.UseSession();
app.UseAntiforgery(); // Placed securely between routing and auth maps

app.UseAuthentication();
app.UseAuthorization();

// Map UI Components
app.MapRazorComponents<App>()
   .AddInteractiveServerRenderMode();

app.MapControllers();

app.MapAuthEndpoints();
app.MapPasskeyEndpoints();

app.Run();
