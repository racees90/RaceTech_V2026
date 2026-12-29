using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using RaceTech.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using RaceTech.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Identity.UI.Services;
using RaceTech.Services;

namespace RaceTech
{
    public class Startup
    {
        public Startup(IConfiguration configuration, IWebHostEnvironment environment)
        {
            Configuration = configuration;
            Environment = environment;
        }

        public IConfiguration Configuration { get; }
        public IWebHostEnvironment Environment { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDatabaseDeveloperPageExceptionFilter();

            var provider = DatabaseConfiguration.GetProvider(Configuration);
            var connectionString = DatabaseConfiguration.ResolveConnectionString(
                Configuration,
                Environment,
                provider);

            services.AddDbContext<ApplicationDbContext>(options =>
            {
                if (DatabaseConfiguration.IsSqlServer(provider))
                {
                    options.UseSqlServer(connectionString);
                }
                else if (DatabaseConfiguration.IsPostgreSql(provider))
                {
                    options.UseNpgsql(connectionString);
                }
                else
                {
                    options.UseSqlite(connectionString);
                }
            });

            var keysPath = DatabaseConfiguration.ResolveDataProtectionKeysPath(Configuration, Environment);
            services.AddDataProtection()
                .PersistKeysToFileSystem(new DirectoryInfo(keysPath))
                .SetApplicationName("RaceTech");

            services.AddDefaultIdentity<ApplicationUser>(options =>
                options.SignIn.RequireConfirmedAccount = false)
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            services.AddTransient<EmailSender>();
            services.AddTransient<IEmailSender>(sp => sp.GetRequiredService<EmailSender>());
            services.AddTransient<ILabEmailSender>(sp => sp.GetRequiredService<EmailSender>());
            services.Configure<AuthMessageSenderOptions>(
                Configuration.GetSection("AuthMessageSenderOptions"));
            services.Configure<SmtpEmailOptions>(options => BindSmtpOptions(Configuration, options));
            services.Configure<PasswordResetOptions>(options => BindPasswordResetOptions(Configuration, options));
            services.AddSingleton<PasswordResetRateLimiter>();
            services.AddSingleton<PublicUrlBuilder>();
            services.AddScoped<PasswordResetService>();
            services.Configure<DataProtectionTokenProviderOptions>(options =>
            {
                var minutes = 60;
                int.TryParse(FirstConfig(Configuration, "PasswordReset:TokenLifetimeMinutes", "PASSWORD_RESET_TOKEN_MINUTES"), out var configured);
                options.TokenLifespan = TimeSpan.FromMinutes(configured > 0 ? configured : minutes);
                if (int.TryParse(FirstConfig(Configuration, "PasswordReset:TokenLifetimeSeconds", "PASSWORD_RESET_TOKEN_SECONDS"), out var seconds) && seconds > 0)
                {
                    options.TokenLifespan = TimeSpan.FromSeconds(seconds);
                }
            });
            services.Configure<SecurityStampValidatorOptions>(options =>
            {
                options.ValidationInterval = TimeSpan.Zero;
            });
            services.AddScoped<LabSyncService>();
            services.AddScoped<DashboardService>();
            services.AddScoped<LabAccessService>();

            services.AddAntiforgery(options =>
            {
                options.HeaderName = "RequestVerificationToken";
            });

            services.AddControllers();
            services.AddRazorPages(options =>
            {
                options.Conventions.AuthorizeFolder("/Shared/Customer_Data");
                options.Conventions.AuthorizeFolder("/Shared/Micrometer_Data");
                options.Conventions.AuthorizeFolder("/Shared/Micrometer_Calibration_Data");
                options.Conventions.AuthorizeFolder("/Shared/Dimension_Data");
                options.Conventions.AuthorizeFolder("/Shared/InstrumentType_Data");
                options.Conventions.AuthorizeFolder("/Shared/Instrument_Data");
                options.Conventions.AuthorizeFolder("/Shared/Calibration_Data");
                options.Conventions.AuthorizeFolder("/Shared/UncertaintyModel_Data");
                options.Conventions.AuthorizePage("/Search");
                options.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
                options.Conventions.AuthorizePage("/Shared/Index");
                options.Conventions.AllowAnonymousToPage("/Index");
                options.Conventions.AllowAnonymousToPage("/Privacy");
                options.Conventions.AllowAnonymousToPage("/Error");
            });

            services.AddAuthorization(options =>
            {
                options.AddPolicy("AdminOnly", policy => policy.RequireRole(LabRoles.Admin));
            });

            services.AddHealthChecks()
                .AddDbContextCheck<ApplicationDbContext>();

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.KnownNetworks.Clear();
                options.KnownProxies.Clear();
            });

            services.Configure<IdentityOptions>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequireUppercase = true;
                options.Password.RequiredLength = 6;
                options.Password.RequiredUniqueChars = 1;

                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = true;

                options.User.AllowedUserNameCharacters =
                    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
                options.User.RequireUniqueEmail = false;
            });

            services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromHours(12);
                options.SlidingExpiration = true;

                options.LoginPath = "/Identity/Account/Login";
                options.AccessDeniedPath = "/Identity/Account/AccessDenied";

                options.Events.OnRedirectToLogin = context =>
                {
                    if (IsApiRequest(context.Request))
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        return Task.CompletedTask;
                    }

                    context.Response.Redirect(context.RedirectUri);
                    return Task.CompletedTask;
                };

                options.Events.OnRedirectToAccessDenied = context =>
                {
                    if (IsApiRequest(context.Request))
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return Task.CompletedTask;
                    }

                    context.Response.Redirect(context.RedirectUri);
                    return Task.CompletedTask;
                };
            });
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            app.UseForwardedHeaders();

            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            if (DatabaseConfiguration.ShouldUseHttpsRedirection(Configuration))
            {
                app.UseHttpsRedirection();
            }

            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapRazorPages();
                endpoints.MapControllers();
                endpoints.MapHealthChecks("/health");
            });

            DatabaseStartup.Initialize(app);
            IdentityBootstrap.Seed(app);
        }

        private static void BindSmtpOptions(IConfiguration configuration, SmtpEmailOptions options)
        {
            configuration.GetSection("Smtp").Bind(options);
            options.Host = FirstConfig(configuration, "Smtp:Host", "SMTP_HOST") ?? options.Host;
            if (int.TryParse(FirstConfig(configuration, "Smtp:Port", "SMTP_PORT"), out var port) && port > 0)
            {
                options.Port = port;
            }

            options.Username = FirstConfig(configuration, "Smtp:Username", "SMTP_USERNAME") ?? options.Username;
            options.Password = FirstConfig(configuration, "Smtp:Password", "SMTP_PASSWORD") ?? options.Password;
            options.FromAddress = FirstConfig(configuration, "Smtp:FromAddress", "SMTP_FROM_ADDRESS") ?? options.FromAddress;
            options.FromName = FirstConfig(configuration, "Smtp:FromName", "SMTP_FROM_NAME") ?? options.FromName ?? "RaceTech";
            options.TlsMode = FirstConfig(configuration, "Smtp:TlsMode", "SMTP_TLS_MODE") ?? options.TlsMode ?? "StartTls";
        }

        private static void BindPasswordResetOptions(IConfiguration configuration, PasswordResetOptions options)
        {
            configuration.GetSection("PasswordReset").Bind(options);
            options.PublicBaseUrl = FirstConfig(configuration, "PasswordReset:PublicBaseUrl", "PUBLIC_BASE_URL") ?? options.PublicBaseUrl;
            if (int.TryParse(FirstConfig(configuration, "PasswordReset:TokenLifetimeMinutes", "PASSWORD_RESET_TOKEN_MINUTES"), out var minutes) && minutes > 0)
            {
                options.TokenLifetimeMinutes = minutes;
            }

            if (int.TryParse(FirstConfig(configuration, "PasswordReset:MaxRequestsPerWindow", "PASSWORD_RESET_MAX_REQUESTS"), out var maxRequests) && maxRequests > 0)
            {
                options.MaxRequestsPerWindow = maxRequests;
            }
        }

        private static string FirstConfig(IConfiguration configuration, params string[] keys)
        {
            foreach (var key in keys)
            {
                var value = configuration[key];
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }

                value = System.Environment.GetEnvironmentVariable(key);
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }

            return null;
        }

        private static bool IsApiRequest(HttpRequest request)
        {
            return request.Path.StartsWithSegments("/api")
                || request.Path.StartsWithSegments("/health");
        }
    }
}
