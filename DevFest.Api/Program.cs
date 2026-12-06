using System.Text.Json;
using System.Text.Json.Serialization;
using DevFest.Api.Filters;
using DevFest.Api.Options;
using DevFest.Application;
using DevFest.Application.Modules.Identity;
using DevFest.Application.Modules.Media;
using DevFest.Application.Modules.Notifications;
using DevFest.Firebase;
using DevFest.Infrastructure.Security;
using DevFest.Api.Extensions;
using DevFest.Api.Middleware;
using DevFest.Infrastructure;
using DevFest.Infrastructure.Data;
using DevFest.Redis;
using DevFest.Storage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Scalar.AspNetCore;

try
{
    // .env : chargé dans tous les environnements, AVANT CreateBuilder (le builder lit les variables à sa création).
    // NoClobber : une variable déjà définie sur l'hôte / le conteneur (env_file, Azure...) l'emporte sur le fichier.
    // TraversePath : cherche le .env en remontant les dossiers (DevFest.Api/ -> racine du dépôt).
    try
    {
        DotNetEnv.Env.NoClobber().TraversePath().Load();
    }
    catch (FileNotFoundException)
    {
        // Pas de .env (ex. image Docker) : on utilise uniquement les variables d'environnement de l'hôte.
    }
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddRedis(builder.Configuration);
    builder.Services.AddFirebase();
    builder.Services.AddStorage(builder.Configuration, builder.Environment.ContentRootPath);
    builder.Services.AddOptions<RateLimitingOptions>()
        .Bind(builder.Configuration.GetSection(RateLimitingOptions.SectionName))
        .Validate(options => options.TokenLimit > 0 && options.TokensPerPeriod > 0
                             && options.ReplenishmentPeriodSeconds > 0,
            "Rate limiting values must be greater than zero.")
        .ValidateOnStart();

    var authConfig = new AuthConfig(builder.Configuration.GetValue("Auth:RefreshTtlSeconds", 2_592_000));
    var mediaConfig = new MediaConfig(
        builder.Configuration.GetValue("Storage:UploadUrlTtlSeconds", 900),
        builder.Configuration.GetValue("Storage:DownloadUrlTtlSeconds", 300));
    var offsets = builder.Configuration.GetSection("Reminders:DeadlineOffsetsHours").Get<int[]>() ?? [24, 2];
    var reminderConfig = new ReminderConfig(offsets,
        builder.Configuration.GetValue("Reminders:MaxLatenessMinutes", 15));

    builder.Services.AddSingleton(authConfig);
    builder.Services.AddSingleton(mediaConfig);
    builder.Services.AddSingleton(reminderConfig);

    var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
    if (jwt.KeyBytes.Length < 32 || jwt.Secret.StartsWith("REPLACE_ME", StringComparison.Ordinal))
        throw new InvalidOperationException("Jwt__Secret must be set to a random value of at least 32 bytes.");
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = JwtTokenIssuer.ValidationParameters(jwt);
        });
    builder.Services.AddAuthorization();

    var trustProxyHops = builder.Configuration.GetValue("TrustProxyHops", 0);
    if (trustProxyHops > 0)
    {
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = trustProxyHops;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
    }

    // Comma-separated list. Empty: any origin is accepted.
    var origins = (builder.Configuration["Cors:AllowedOrigins"] ?? "")
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    {
        if (origins.Length > 0) policy.WithOrigins(origins);
        else policy.AllowAnyOrigin();
        policy.AllowAnyHeader().AllowAnyMethod();
    }));

    builder.Services.AddControllers(options =>
        {
            options.Filters.Add<DomainExceptionFilter>();
        })
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

    builder.Services.Configure<ApiBehaviorOptions>(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var messages = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .SelectMany(entry => entry.Value!.Errors.Select(error =>
                    string.IsNullOrWhiteSpace(error.ErrorMessage) ? $"{entry.Key} is invalid" : error.ErrorMessage))
                .ToList();

            return new BadRequestObjectResult(new { error = "invalid", message = string.Join("; ", messages) });
        };
    });

    builder.Services.AddOpenApi();

    var app = builder.Build();

    // using (var scope = app.Services.CreateScope())
    // {
    //     var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    //     var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    //     var seedApp = config.GetSection("Seed:Application").Get<SeedApplicationOptions>();
    //
    //     // Create/update the schema first, in every environment
    //     await context.Database.MigrateAsync();
    //
    //     // Scopes, roles, overlord and the configured application run everywhere (idempotent).
    //     // Fake users and apps only run with --seed.
    //     await DbInitializer.SeedAsync(
    //         context,
    //         PasswordHasher.Hash,
    //         config["Seed:OverlordEmail"],
    //         config["Seed:OverlordPassword"],
    //         seedApp,
    //         includeFakeData: args.Contains("--seed"));
    // }

    if (!app.Environment.IsProduction())
    {
        app.MapOpenApi();

        app.MapScalarApiReference();

        app.MapGet("/", () => Results.Redirect("/scalar/v1"));
    }

    app.UseHttpsRedirection();
    app.UseForwardedHeaders();
    app.UseCors();
    app.UseWhen(context => !context.Request.Path.StartsWithSegments("/health"),
        branch => branch.UseMiddleware<RateLimitingMiddleware>());


    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "devfest-api" }));

    await DatabaseExtensions.InitializeAsync(app.Services, app.Configuration);

    app.Run();
}
catch (Exception ex)
{
    Console.WriteLine(ex);
    throw;
}

public partial class Program;
