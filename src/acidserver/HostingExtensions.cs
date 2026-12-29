using Duende.IdentityServer;
using Duende.IdentityServer.Services;
using IdentityServerAspNetIdentity.Data;
using IdentityServerAspNetIdentity.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace IdentityServerAspNetIdentity;

internal static class HostingExtensions
{
    public static WebApplication ConfigureServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddRazorPages();

        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

        builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        builder.Services.AddTransient<IProfileService, ProfileService>();

        // Persist the Data Protection key ring alongside the IdentityServer signing
        // keys. In containers the default (~/.aspnet/DataProtection-Keys) lives in the
        // ephemeral layer, so every restart rotates data protection keys and cannot
        // unprotect the stored signing key ("Error unprotecting the IdentityServer
        // signing key ..."), which is logged as ERR on every request.
        var dataProtectionKeysPath = Path.Combine(builder.Environment.ContentRootPath, "keys", "dataprotection");
        Directory.CreateDirectory(dataProtectionKeysPath);
        builder.Services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));

        var acidConfig = builder.Configuration.GetSection("AcidServer").Get<AcidServerConfig>() ?? new AcidServerConfig();

        builder.Services.AddCors();

        builder.Services
            .AddIdentityServer(options =>
            {
                options.Events.RaiseErrorEvents = true;
                options.Events.RaiseInformationEvents = true;
                options.Events.RaiseFailureEvents = true;
                options.Events.RaiseSuccessEvents = true;
                // DiagnosticOptions has no disable flag; a 49-day interval effectively
                // disables the hourly "Diagnostic data" INF dump (~6KB JSON of full server state).
                // Do not exceed ~49.7 days: the dump runs on a PeriodicTimer, whose period
                // is capped at uint.MaxValue ms — a longer value crashes the
                // DiagnosticHostedService at startup (ArgumentOutOfRangeException 'period').
                options.Diagnostics.LogFrequency = TimeSpan.FromDays(49);
            })
            .AddInMemoryIdentityResources(Config.IdentityResources)
            .AddInMemoryApiResources(Config.ApiResources)
            .AddInMemoryApiScopes(Config.ApiScopes)
            .AddInMemoryClients(Config.GetClients(acidConfig.Clients))
            .AddAspNetIdentity<ApplicationUser>()
            .AddLicenseSummary();

        // Small authenticated APIs (currently /api/users/search) served alongside OIDC.
        // Tokens are validated against THIS server's own OIDC metadata — the same
        // Authority-based scheme the sibling APIs use, pinned to the configured
        // externally visible base URL so the reverse-proxy path base can't drift it.
        // Named scheme "Bearer" only — IdentityServer's cookie defaults stay untouched.
        builder.Services.AddControllers();
        builder.Services
            .AddAuthentication()
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.Authority = acidConfig.SelfAuthority;
                options.Audience = "api.knowledgebuilder";
                options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
            });

        return builder.Build();
    }

    public static WebApplication ConfigurePipeline(this WebApplication app)
    {
        app.UseSerilogRequestLogging();

        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseHttpsRedirection();
        }

        var corsOrigins = app.Configuration.GetSection("AcidServer:AllowedCorsOrigins").Get<string[]>() ?? [];

        app.UseCors(option =>
        {
            option.WithOrigins(corsOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        });

        app.UseStaticFiles();
        app.UseRouting();
        app.UseIdentityServer();
        app.UseAuthorization();

        app.MapRazorPages()
            .RequireAuthorization();

        // Controllers carry explicit [Authorize(scheme: Bearer)] — the Razor UI keeps
        // its cookie-default scheme untouched.
        app.MapControllers();

        return app;
    }
}
