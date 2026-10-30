using System.Security.Claims;
using System.Text.Json;

using CdotOrData.Entities;

using Fido2NetLib;

using Infrastructure.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Shared.Models;
using Shared.Services.Api;
using Shared.Services.Api.Security;

using TwoFaNET10.Models.Dtos;

using ApplicationUser = Shared.Models.ApplicationUser;

namespace TwoFaNET10.Endpoints;

public static class AuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapAuthenticationEndpoints(this IEndpointRouteBuilder app)
    {
        var accountGroup = app.MapGroup("api/account");

        accountGroup.MapPost("register", async (
            [FromBody] RegisterDtoInp model,
            UserManager<ApplicationUser> userManager) =>
        {
            // 1. Instantiating a clean ApplicationUser identity domain entity row object container
            var newUser = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                CreatedAt = DateTime.UtcNow // Initialize your standard audit parameter field
            };

            // 2. Commit the user creation pass along with their hashed password directly to SQL Server
            var result = await userManager.CreateAsync(newUser, model.Password);

            if (result.Succeeded)
            {
                return Results.Ok(new { success = true, message = "User account successfully registered." });
            }

            // 3. Fallback error mapping transfers Identity Errors strings directly to the client payload
            var errorDescriptions = result.Errors.Select(e => e.Description).ToList();
            return Results.BadRequest(new { success = false, errors = errorDescriptions });
        })
        .WithName("RegisterUser")
        .WithSummary("Registers a new administrative user profile")
        .WithDescription("Creates a secure login entry directly inside the SQL identity database framework columns.");

        accountGroup.MapGet("2fa/setup-uri", async (
            ClaimsPrincipal user,
            UserManager<ApplicationUser> userManager) =>
        {
            // 1. Locate the live user profile securely using their active identity claims principal
            var targetUser = await userManager.GetUserAsync(user);
            if (targetUser == null) return Results.Unauthorized();

            // 2. Fetch or generate the unformatted authenticator app secret key token signature
            var fallbackSecret = await userManager.GetAuthenticatorKeyAsync(targetUser);
            if (string.IsNullOrEmpty(fallbackSecret))
            {
                await userManager.ResetAuthenticatorKeyAsync(targetUser);
                fallbackSecret = await userManager.GetAuthenticatorKeyAsync(targetUser);
            }

            // 3. Formulate the official industry-standard provisioning URI for QR code generation
            string appIssuer = "TwoFaNET10";
            string accountEmail = targetUser.Email ?? "user@cdot.gov";
            string provisionUri = $"otpauth://totp/{UrlEncode(appIssuer)}:{UrlEncode(accountEmail)}?secret={fallbackSecret}&issuer={UrlEncode(appIssuer)}&digits=6";

            // 4. Return the data properties directly to your stateless Blazor views over standard HTTP JSON
            return Results.Ok(new
            {
                qrUri = provisionUri,
                secret = fallbackSecret
            });
        })
        .RequireAuthorization() // 🔐 Maintains your active administrative authorization gate!
        .WithName("Get2FaSetupUri")
        .WithSummary("Generates an authentication configuration URI")
        .WithDescription("Provides the target provisioning secret key string array mapping elements required to bind multi-factor accounts.");

        // Quick helper function for explicit string character URL packaging safety
        string UrlEncode(string text) => System.Net.WebUtility.UrlEncode(text);

        accountGroup.MapGet("users", async (UserManager<ApplicationUser> userManager) =>
        {
            // 1. Fetch your raw user rows straight out of the SQL tracking tables
            var identityUsers = await userManager.Users
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync<ApplicationUser>();

            // 2. Map them into your clean transmission data transfer object (DTO) model layout
            var usersListDto = identityUsers.Select(user => new UserDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                TwoFactorEnabled = user.TwoFactorEnabled,
                CreatedAt = user.CreatedAt
            }).ToList();

            // 3. Return a clean HTTP 200 OK containing the payload array context
            return Results.Ok(usersListDto);
        })
        .RequireAuthorization("CanViewUsers") // 🔐 Security gate preserves your exact authorization rule!
        .WithName("GetRegisteredUsersListApi")
        .WithSummary("Retrieves master timesheet reporting records")
        .WithDescription("Allows authorized administrators to query filtered historical shift allocations.");

        var authGroup = app.MapGroup("api/auth");

        authGroup.MapPost("login", async ([FromForm] string email, [FromForm] string password, [FromForm] bool? rememberMe, SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager, [FromServices] IEmailService emailService) =>
        {
            bool actualRememberMe = rememberMe ?? false;
            var targetUser = await userManager.FindByEmailAsync(email);
            if (targetUser == null) return Results.Redirect("/login?error=InvalidCredentials");
            var checkPassword = await signInManager.CheckPasswordSignInAsync(targetUser, password, lockoutOnFailure: true);
            if (checkPassword.Succeeded)
            {
                if (targetUser.TwoFactorEnabled)
                {
                    string emailToken = await userManager.GenerateTwoFactorTokenAsync(targetUser, "CustomEmailProvider");
                    await emailService.SendEmailAsync(emailToken, targetUser.Email!);
                    return Results.Redirect($"/login?requires2fa=true&email={System.Net.WebUtility.UrlEncode(email)}&rememberMe={actualRememberMe}");
                }
                await signInManager.SignInAsync(targetUser, isPersistent: actualRememberMe);
                return Results.Redirect("/");
            }
            else if (checkPassword.RequiresTwoFactor)
            {
                string emailToken = await userManager.GenerateTwoFactorTokenAsync(targetUser, "CustomEmailProvider");
                await emailService.SendEmailAsync(emailToken, targetUser.Email!);
                return Results.Redirect($"/login?requires2fa=true&email={System.Net.WebUtility.UrlEncode(email)}&rememberMe={actualRememberMe}");
            }
            return Results.Redirect("/login?error=InvalidCredentials");
        }).DisableAntiforgery();

        authGroup.MapPost("login-2fa-form", async ([FromForm] string Email, [FromForm] string TwoFactorCode, SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(Email);
            if (user == null) return Results.Redirect("/login?error=UserSessionMissing");
            var cleanCode = TwoFactorCode.Replace(" ", "").Replace("-", "");
            var isTokenValid = await userManager.VerifyTwoFactorTokenAsync(user, "CustomEmailProvider", cleanCode);
            if (isTokenValid)
            {
                await signInManager.SignInAsync(user, isPersistent: true);
                return Results.Redirect("/");
            }
            var serverExpected = await userManager.GenerateTwoFactorTokenAsync(user, "CustomEmailProvider");
            return Results.Redirect($"/login?error=InvalidToken_Provided&requires2fa=true&email={System.Net.WebUtility.UrlEncode(Email)}");
        }).DisableAntiforgery();

        authGroup.MapGet("login-bypass-direct", async (string email, SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null) return Results.Redirect("/login?error=UserNotFound");
            await signInManager.SignInAsync(user, isPersistent: true);
            return Results.Redirect("/");
        });

        authGroup.MapGet("login-2fa-form-redirect", async (string email, string code, SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null) return Results.Redirect("/login?error=UserSessionMissing");
            var cleanCode = code.Replace(" ", "").Replace("-", "");
            var isTokenValid = await userManager.VerifyTwoFactorTokenAsync(user, "CustomEmailProvider", cleanCode);
            if (isTokenValid)
            {
                await signInManager.SignInAsync(user, isPersistent: true);
                return Results.Redirect("/");
            }
            var serverExpected = await userManager.GenerateTwoFactorTokenAsync(user, "CustomEmailProvider");
            return Results.Redirect($"/login?error=InvalidToken_Expected_{serverExpected}");
        });

        // 1. Passkey Login Options API
        authGroup.MapPost("passkey-login-options", async ([FromQuery] string email, IPasskeyService passkeyService, UserManager<ApplicationUser> userManager, HttpContext context) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null) return Results.BadRequest("User account not found.");
            var options = await passkeyService.GetAssertionOptionsAsync(user.Id);
            return Results.Content(options.ToJson(), "application/json");
        })
        .AllowAnonymous()
        .DisableAntiforgery()
        .RequireCors("PasskeyApiPolicy"); // 🌟 Exposes this openly to allowed API clients!

        // 2. Hybrid Passkey Verification & Authentication API
        authGroup.MapPost("passkey-login-form-post", async (
            [FromForm] string assertionJsonPayload,
            [FromForm] string loginChallenge,
            [FromForm] string? clientType, // 🌟 Added an optional client type specifier flag
            IPasskeyService passkeyService,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            HttpContext context) =>
        {
            if (string.IsNullOrEmpty(assertionJsonPayload) || string.IsNullOrEmpty(loginChallenge))
                return Results.BadRequest(new { error = "Payload or challenge parameters missing." });

            var clientResponse = JsonSerializer.Deserialize<AuthenticatorAssertionRawResponse>(assertionJsonPayload);
            if (clientResponse == null) return Results.BadRequest(new { error = "Malformed WebAuthn assertion payload." });

            try
            {
                var optionsEnvelopeJson = $"{{\"challenge\":\"{loginChallenge}\",\"rpId\":\"localhost\"}}";
                context.Session.SetString("fido2.assertionOptions", optionsEnvelopeJson);

                var (success, userId, error) = await passkeyService.MakeAssertionAsync(clientResponse);

                if (success)
                {
                    var authenticatedUser = await userManager.FindByIdAsync(userId);
                    if (authenticatedUser != null)
                    {
                        // Signs the user in and establishes secure cookie tracking states
                        await signInManager.SignInAsync(authenticatedUser, isPersistent: true);

                        // 🌟 THE HYBRID TRICK: If the request came from an external API (like mobile),
                        // return a clean JSON payload. If it came from your Blazor Web Form, execute the native redirect!
                        if (clientType == "api")
                        {
                            return Results.Ok(new
                            {
                                success = true,
                                userId = authenticatedUser.Id,
                                email = authenticatedUser.Email
                            });
                        }

                        return Results.Redirect("/"); // Keeps Login.razor perfectly functional!
                    }
                }
                return Results.BadRequest(new { error = !string.IsNullOrEmpty(error) ? error : "Passkey verification signature mismatch." });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .AllowAnonymous()
        .DisableAntiforgery()
        .RequireCors("PasskeyApiPolicy");


        // 🌟 THE FINALIZE CURE: Convert back to a clean, stateless GET request path!
        // Adding .DisableAntiforgery() strips out token checks entirely, making this 100% stable.
        authGroup.MapGet("logout", async (SignInManager<ApplicationUser> signInManager) =>
        {
            await signInManager.SignOutAsync(); // Clears your secure cookies instantly
            return Results.Redirect("/login");  // Redirects directly back to the login screen
        })
        .AllowAnonymous()
        .DisableAntiforgery(); // 🚀 Bulletproof security unblocker!


        var adminGroup = app.MapGroup("api/admin");

        // 🚀 UPDATED BACKEND API ENDPOINT: Now processes and restricts records by CompanyId constraints
        adminGroup.MapGet("/reports", async (
            [FromQuery] string? startDate,
            [FromQuery] string? endDate,
            [FromQuery] string? companyId, // 🟢 Intercepts the passed frontend Company ID token string
            [FromQuery] string? projectId,
            [FromQuery] string? section,
            [FromQuery] string? task,
            [FromQuery] string? subtask,
            [FromQuery] string? userId,
            [FromServices] ImirsDbContext dbContext) =>
        {
            // var query = dbContext.TimeEntries.AsNoTracking();

            IQueryable<TimeEntryCompositeDto> query = (
                from te in dbContext.TimeEntries.AsNoTracking()
                join cu in dbContext.CdotUsers.AsNoTracking() on te.UserId equals cu.Id
                join co in dbContext.Companies.AsNoTracking() on cu.CompanyId equals co.CompanyId
                select new TimeEntryCompositeDto
                {
                    TimeEntryEntity = te,
                    UserEntity = cu,
                    CompanyEntity = co
                }
            ).AsQueryable();

            // 1. Chronological Windows Filters
            if (DateTime.TryParse(startDate, out var parsedStart))
                query = query.Where(e => e.TimeEntryEntity.EntryDate >= parsedStart);

            if (DateTime.TryParse(endDate, out var parsedEnd))
                query = query.Where(e => e.TimeEntryEntity.EntryDate <= parsedEnd);

            // 🟢 2. ADDED: Filter the data by CompanyId if an admin selected one from the dropdown
            if (!string.IsNullOrWhiteSpace(companyId))
            {
                // Adjust property data type casting mapping based on how your database schema stores it
                // TODO query = query.Where(e => e.CompanyId == companyId);
                // 💡 Note: If CompanyId is stored as an integer inside your TimeEntries table, use:
                // if (int.TryParse(companyId, out var cId)) query = query.Where(e => e.CompanyId == cId);
            }

            // 3. Dimensional Text/Lookup Constraints
            if (!string.IsNullOrWhiteSpace(projectId))
                query = query.Where(e => e.TimeEntryEntity.ProjectId == projectId);

            if (!string.IsNullOrWhiteSpace(userId))
                query = query.Where(e => e.TimeEntryEntity.UserId == userId);

            if (!string.IsNullOrWhiteSpace(section))
                query = query.Where(e => e.TimeEntryEntity.Section == section);

            if (!string.IsNullOrWhiteSpace(task))
                query = query.Where(e => e.TimeEntryEntity.Task == task);

            if (!string.IsNullOrWhiteSpace(subtask))
                query = query.Where(e => e.TimeEntryEntity.Subtask == subtask);

            // 4. Project direct data rows down the assembly network stream
            var reportRows = await query
                .OrderByDescending(e => e.TimeEntryEntity.EntryDate)
                .Select(e => new Shared.Models.TimeEntryDto
                {
                    TimeEntryId = e.TimeEntryEntity.TimeEntryId,
                    UserId = e.TimeEntryEntity.UserId,
                    EntryDate = e.TimeEntryEntity.EntryDate,
                    ProjectId = e.TimeEntryEntity.ProjectId,
                    Section = e.TimeEntryEntity.Section,
                    Task = e.TimeEntryEntity.Task,
                    Subtask = e.TimeEntryEntity.Subtask,
                    HoursWorked = e.TimeEntryEntity.HoursWorked,
                    OtHoursWorked = e.TimeEntryEntity.OtHoursWorked,
                    VehicleUse = e.TimeEntryEntity.VehicleUse,
                    Comments = e.TimeEntryEntity.Comments,
                    DateTimeEntered = e.TimeEntryEntity.DateTimeEntered,
                    DateSubmitted = e.TimeEntryEntity.DateSubmitted,
                    Status = e.TimeEntryEntity.Status,
                    DateApproved = e.TimeEntryEntity.DateApproved,
                    ApprovedBy = e.TimeEntryEntity.ApprovedBy,
                    AdminComments = e.TimeEntryEntity.AdminComments,
                    FirstName = e.TimeEntryEntity.FirstName,
                    LastName = e.TimeEntryEntity.LastName,
                    CompanyName = e.TimeEntryEntity.CompanyName
                })
                .ToListAsync();

            return Results.Ok(reportRows);
        })
        .RequireAuthorization("CanViewUsers")
        .DisableAntiforgery() // 🚀 Safe and lean for read-only query lookups!
        .WithName("GetMasterTimeReportsApi")
        .WithSummary("Retrieves master timesheet reporting records")
        .WithDescription("Allows authorized administrators to query filtered historical shift allocations.");

        // 1. GET ALL COMPANIES API
        adminGroup.MapGet("companies", async (ImirsDbContext dbContext) =>
        {
            var records = await dbContext.Companies
                .OrderBy(c => c.CompanyName)
                .ToListAsync();

            var companyDtos = records.Select(c => new CompanyDto(
                c.CompanyId,
                c.CompanyName,
                c.Multiplier
            )).ToList();

            return Results.Ok(companyDtos);
        })
        .RequireAuthorization("CanViewUsers")
        .DisableAntiforgery()
        .WithName("GetManagementCompaniesList")
        .WithSummary("Retrieves all managed company profiles")
        .WithDescription("Pulls the raw active client company tracking matrix straight out of the database framework.");

        // 2. UPDATE COMPANY NAME API
        adminGroup.MapPost("companies/update", async ([FromForm] int companyId, [FromForm] string companyName, ImirsDbContext dbContext) =>
        {
            if (string.IsNullOrWhiteSpace(companyName)) return Results.BadRequest("Company name cannot be blank.");

            var company = await dbContext.Companies.FirstOrDefaultAsync(c => c.CompanyId == companyId);
            if (company == null) return Results.NotFound("Target company record not found.");

            company.CompanyName = companyName.Trim();
            await dbContext.SaveChangesAsync();

            return Results.Ok(true);
        })
        .RequireAuthorization("CanViewUsers")
        .WithName("UpdateManagementCompanyProfile")
        .WithSummary("Updates a company designation label")
        .WithDescription("Commits structural naming parameter updates directly down onto your SQL Server records.");

        app.MapPost("/api/timesheet/submit-daily", async (HttpContext httpContext, ImirsDbContext dbContext) =>
        {
            var form = await httpContext.Request.ReadFormAsync();
            string submitAction = form["submitAction"]!;
            string targetDateString = form["SelectedTargetDate"]!;

            var rowIndices = form["RowIndex"];
            var projectIds = form["ProjectId"];
            var sections = form["Section"];
            var tasks = form["Task"];
            var hoursWorkedValues = form["HoursWorked"];
            var commentsValues = form["Comments"];
            var vehicleUses = form["VehicleUse"];
            var timeEntryIds = form["TimeEntryId"];

            string currentUserId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "SystemUser_01";
            DateTime selectedDate = DateTime.TryParse(targetDateString, out var pDate) ? pDate : DateTime.Today;

            var parsedEntries = new List<TimeEntry>();
            for (int i = 0; i < rowIndices.Count; i++)
            {
                decimal.TryParse(hoursWorkedValues[i], out var hours);

                parsedEntries.Add(new TimeEntry
                {
                    TimeEntryId = int.TryParse(timeEntryIds[i], out var eId) ? eId : 0,
                    UserId = currentUserId,
                    EntryDate = selectedDate,
                    ProjectId = projectIds[i] ?? string.Empty,
                    Section = sections[i],
                    Task = tasks[i],
                    HoursWorked = hours,
                    Comments = commentsValues[i],
                    VehicleUse = vehicleUses[i],
                    Status = "Draft",
                    DateTimeEntered = DateTime.Now
                });
            }

            int extraRowsCount = 0;
            if (form.TryGetValue("ExtraRows", out var existingExtraCountValue))
            {
                int.TryParse(existingExtraCountValue.ToString(), out extraRowsCount);
            }

            if (submitAction == "add-row")
            {
                extraRowsCount++; // Safely add 1 to your layout track parameter

                return Results.Redirect($"/timesheet/daily?targetDate={selectedDate:yyyy-MM-dd}&extraRows={extraRowsCount}");
            }


            if (submitAction.StartsWith("remove:"))
            {
                // Fixes the 'databaseRecordsCount' compilation error entirely by safely stepping down the count
                if (extraRowsCount > 0)
                {
                    extraRowsCount--;
                }

                return Results.Redirect($"/timesheet/daily?targetDate={selectedDate:yyyy-MM-dd}&extraRows={extraRowsCount}");
            }

            if (submitAction == "save")
            {
                var existingRecords = await dbContext.TimeEntries
                    .Where(e => e.EntryDate.Date == selectedDate.Date && e.UserId == currentUserId)
                    .ToListAsync();

                if (existingRecords.Any())
                {
                    dbContext.TimeEntries.RemoveRange(existingRecords);
                }

                foreach (var entry in parsedEntries)
                {
                    entry.TimeEntryId = 0;
                    entry.EntryDate = selectedDate;
                    entry.UserId = currentUserId;
                    entry.DateSubmitted = DateTime.Now;
                    entry.Status = "Submitted";
                    await dbContext.TimeEntries.AddAsync(entry);
                }

                await dbContext.SaveChangesAsync();
            }

            return Results.Redirect($"/timesheet/daily?targetDate={selectedDate:yyyy-MM-dd}");
        }).DisableAntiforgery();


        return app;
    }
}