    using System;
    using ASPNetCoreIdentityCustomFields.Data;
    using BAL;
    using Microsoft.AspNetCore.Authentication;
    using Microsoft.AspNetCore.Authentication.Cookies;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.CookiePolicy;
    using Microsoft.AspNetCore.DataProtection;
    using Microsoft.AspNetCore.Diagnostics;
    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.Http.Features;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.CodeAnalysis.Options;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.FileProviders;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Hosting.Internal;
    using swas.BAL;
    using swas.BAL.DTO;
    using swas.BAL.Helpers;
    using swas.BAL.Interfaces;
    using swas.BAL.Repository;
    using swas.BAL.Utility;
    using swas.DAL;
    using swas.DAL.Logger;
    using swas.DAL.Models;
    using swas.Exceptions;
    using swas.UI.Controllers;
    using swas.UI.Helpers;
    using swas.UI.Middleware;
    using swas.UI.Models;
    using swas.UI.NewFolder;
    using swas.UI.Services;

    var builder = WebApplication.CreateBuilder(args);
    string connectionString = Environment.GetEnvironmentVariable("ConnectionStrings") ?? string.Empty;

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new Exception("Connection string not found in environment variables.");
    }

    builder.Services.AddDbContext<ApplicationDbContext>(options =>options.UseSqlServer(connectionString));

    builder.Services.AddInfrastructure();
    builder.Services.AddScoped<PdfCertificateBuilder>();
    builder.Services.AddScoped<LoginCryptoKeyService>();
    builder.Services.AddScoped<Appointmentservice>();

    builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
    builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
    builder.Services.AddTransient<IClaimsTransformation, UnitClaimsTransformation>();

    // ===============================
    // IDENTITY
    // ===============================
    builder.Services
        .AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireDigit = true;
            options.Password.RequiredLength = 7;
            options.Password.RequiredUniqueChars = 1;
            options.User.RequireUniqueEmail = false;

            options.SignIn.RequireConfirmedAccount = true;
            options.SignIn.RequireConfirmedEmail = false;
        }).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();

    builder.Services.Configure<DataProtectionTokenProviderOptions>(opt =>
    {
        opt.TokenLifespan = TimeSpan.FromMinutes(5);
    });

    builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    {
        options.ValidationInterval = TimeSpan.FromSeconds(0);
    });

    // ===============================
    // CORS
    // ===============================
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowArmyApp", policy =>
        {
            var allowedOrigins = new[]
            {

                "https://dgisapp.army.mil:55102"
            };

            policy.SetIsOriginAllowed(origin =>
            {
                return allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase);
            });

            // Only allow specific methods
            policy.WithMethods("GET", "POST", "HEAD");

            // Only allow specific headers
            policy.WithHeaders(
                "Authorization",
                "Content-Type",
                "X-Requested-With",
                "RequestVerificationToken"
            );
            // Allow credentials (cookies, auth headers)
            policy.AllowCredentials();

            // Cache preflight for 5 minutes
            policy.SetPreflightMaxAge(TimeSpan.FromMinutes(5));
        });
    });

    // ===============================
    // MVC + FILTERS
    // ===============================
    builder.Services.AddScoped<SanitizeActionFilter>();
    builder.Services.AddControllersWithViews(options =>
    {
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        options.Filters.Add<SanitizeActionFilter>();
        options.Filters.Add<GlobalBadRequestFilter>();
    });

    builder.Services.Configure<IdentityOptions>(opts =>
    {
        opts.Lockout.AllowedForNewUsers = true;
        opts.Lockout.MaxFailedAccessAttempts = 3;
        opts.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    });

    builder.Services.AddSession(options =>
    {
        options.IdleTimeout = TimeSpan.FromMinutes(20);
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        // When the code is published on IAM, these two lines are commented out.
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        //------------------- End Instructions----------------------
    });

    // ===============================
    // ANTIFORGERY
    // ===============================
    builder.Services.AddAntiforgery(options =>
    {
        options.SuppressXFrameOptionsHeader = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    });

    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.IsEssential = true;

        options.ExpireTimeSpan = TimeSpan.FromMinutes(20);
        options.SlidingExpiration = false;

        options.LoginPath = "/Identity/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Identity/Account/AccessDenied";
    });

    // TempData cookie - only needed if you use TempData
    builder.Services.Configure<CookieTempDataProviderOptions>(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.IsEssential = true;
    });

    // ===============================
    // KESTREL MAX REQUEST SIZE - 100 MB
    // ===============================
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.Limits.MaxRequestBodySize = 100 * 1024 * 1024;
    });



    // ===============================
    // FORM UPLOAD SIZE - 100 MB
    // ===============================
    builder.Services.Configure<FormOptions>(options =>
    {
        options.MultipartBodyLengthLimit = 100 * 1024 * 1024;
    });


    // ===============================
    // RAZOR PAGES
    // ===============================
    builder.Services.AddRazorPages(options =>
    {
        options.Conventions.AuthorizePage("/Identity/Account/Register");
        options.Conventions.ConfigureFilter(new AutoValidateAntiforgeryTokenAttribute());
    });

    // ===============================
    // AUTHORIZATION POLICIES
    // ===============================
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("Admin", policy =>
            policy.RequireRole("Dte"));

        options.AddPolicy("Unit", policy =>
            policy.RequireRole("Unit"));

        options.AddPolicy("StakeHolders", policy =>
            policy.RequireRole("Unit", "Dte"));
    });

    // ===============================
    // DATA PROTECTION / SESSION
    // ===============================
    builder.Services.AddDataProtection();

    builder.Services.AddDistributedMemoryCache();


    builder.Services.AddHttpContextAccessor();

    // ===============================
    // COOKIE POLICY
    // ===============================
    builder.Services.Configure<CookiePolicyOptions>(options =>
    {
        // If true, cookies may not work unless consent is implemented.
        // For internal authenticated app, keep false.
        options.CheckConsentNeeded = context => false;
        options.Secure = CookieSecurePolicy.Always;
        options.HttpOnly = HttpOnlyPolicy.Always;
        options.MinimumSameSitePolicy = SameSiteMode.None;
    });

    // ===============================
    // SIGNALR
    // ===============================
    builder.Services.AddSignalR();

    // ===============================
    // SITE SETTINGS
    // ===============================
    builder.Services.Configure<SiteSettings>(
        builder.Configuration.GetSection("SiteSettings")
    );


    builder.Services.AddResponseCompression(options =>
    {
        options.EnableForHttps = true;
    });
    // ===============================
    // HSTS
    // ===============================
    builder.Services.AddHsts(options =>
    {
        options.MaxAge = TimeSpan.FromDays(180);
        options.IncludeSubDomains = true;
        options.Preload = true;
    });

    // ===============================
    // LOGGING
    // ===============================
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole();

    // Avoid BuildServiceProvider here if possible.
    // If DbLoggerProvider is mandatory, better inject dependencies properly.
    // builder.Logging.AddProvider(new DbLoggerProvider(...));

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
    }
    else
    {
        app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
        {
            var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;

            if (exception != null)
            {
                app.Logger.LogError(exception,
                    "Unhandled exception while processing {Method} {Path}.",
                    context.Request.Method,
                    context.Request.Path);
            }

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            await context.Response.WriteAsJsonAsync(new
            {
                success = false,
                message = "An unexpected error occurred. Please try again later."
            });
        }));

        app.UseHsts();
    }

    // ===============================
    // BLOCK DANGEROUS METHODS + REMOVE HEADERS
    // ===============================
    app.Use(async (ctx, next) =>
    {
        // ========== 0) BLOCK DANGEROUS HTTP METHODS FIRST ==========
        var blockedMethods = new[] { "OPTIONS", "TRACE", "TRACK", "CONNECT" };

        if (blockedMethods.Contains(ctx.Request.Method, StringComparer.OrdinalIgnoreCase))
        {
            // Log for monitoring (optional)
            app.Logger.LogWarning($"Security: Blocked {ctx.Request.Method} request to {ctx.Request.Path}");

            ctx.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
            ctx.Response.Headers["Allow"] = "GET, HEAD, POST"; // Only allowed methods
            await ctx.Response.WriteAsync("Method Not Allowed");
            return; // Stop further processing
        }
        ctx.Response.OnStarting(() =>
        {
            // Remove Server header
            ctx.Response.Headers.Remove("Server");
            ctx.Response.Headers.Remove("Expires");
            ctx.Response.Headers.Remove("X-Powered-By");
            ctx.Response.Headers.Remove("x-aspnet-version");
            return Task.CompletedTask;
        });

        await next();
    });


    // ===============================
    // HTTPS / STATIC FILES
    // ===============================
    app.UseMiddleware<SecurityHeadersMiddleware>();
    app.UseExceptionHandler("/Home/Error");

    app.UseStatusCodePagesWithReExecute(
        "/Home/Error", "?statusCode={0}");
    app.UseHttpsRedirection();
    app.UseStaticFiles();


    app.UseCookiePolicy();

    app.UseRouting();

    app.UseCors("AllowArmyApp");

// IMPORTANT: Session before custom session middleware
app.UseSession();

    // Add your custom session validation middleware here
    app.UseAuthentication();
    app.UseMiddleware<SessionValidationMiddleware>();
    app.UseAuthorization();

    // ===============================
    // ENDPOINTS
    // ===============================
    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");

    app.MapRazorPages();

    app.MapHub<ChatHub>("/chatHub");

    app.Run();
