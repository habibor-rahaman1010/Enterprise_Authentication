using System.Security.Claims;
using ErpAuthorization.Api.ErrorHandling;
using ErpAuthorization.Api.Realtime;
using ErpAuthorization.Api.Security;
using ErpAuthorization.Api.Security.Cookies;
using ErpAuthorization.Api.Security.Permissions;
using ErpAuthorization.Application.Abstractions.Caching;
using ErpAuthorization.Application.Abstractions.Realtime;
using ErpAuthorization.Application.Common.Security;
using ErpAuthorization.Infrastructure;
using ErpAuthorization.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;

namespace ErpAuthorization.Api;

public static class DependencyInjection
{
    private const string DefaultAngularOrigin = "http://localhost:4200";

    /// <summary>
    /// Registers controllers, Swagger, CORS, JWT authentication, permission policies, SignalR and error handling.
    /// </summary>
    public static IServiceCollection AddPresentation(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

        services.Configure<CookieSettings>(configuration.GetSection(CookieSettings.SectionName));
        services.AddScoped<RefreshTokenCookie>();
        services.Configure<RegistrationSettings>(configuration.GetSection(RegistrationSettings.SectionName));

        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        AddCors(services, configuration);
        AddJwtAuthentication(services, configuration);
        AddPermissionAuthorization(services);
        AddRealtime(services, configuration);

        return services;
    }

    /// <summary>
    /// Creates the permission cache at start-up so its Redis invalidation subscription is active from the first request.
    /// </summary>
    public static void WarmUpPermissionCache(this WebApplication app)
    {
        try
        {
            app.Services.GetRequiredService<IUserPermissionCache>();
        }
        catch (Exception exception)
        {
            app.Logger.LogWarning(
                exception,
                "Permission cache could not start eagerly (is Redis reachable?). It will retry on first use.");
        }
    }

    private static void AddCors(IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:Origins").Get<string[]>() ?? [DefaultAngularOrigin];

        // Credentials are required for the refresh-token cookie and for SignalR negotiate.
        services.AddCors(options => options.AddPolicy(ApiEndpoints.AngularCorsPolicy, policy => policy
            .WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));
    }

    private static void AddJwtAuthentication(IServiceCollection services, IConfiguration configuration)
    {
        var jwt = JwtOptions.LoadAndValidate(configuration);

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,

                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(jwt.SigningKeyBytes),

                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),

                    NameClaimType = ClaimTypes.NameIdentifier,
                };

                // Browsers cannot set an Authorization header on WebSocket / SSE connections,
                // so SignalR sends the JWT as "?access_token=" - accepted ONLY for the hub endpoints.
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var isHubRequest = context.HttpContext.Request.Path.StartsWithSegments(ApiEndpoints.HubsPathPrefix);

                        if (!string.IsNullOrEmpty(accessToken) && isHubRequest)
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    },
                };
            });
    }

    private static void AddPermissionAuthorization(IServiceCollection services)
    {
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
    }

    private static void AddRealtime(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IAuthorizationNotifier, SignalRAuthorizationNotifier>();

        // Redis backplane: realtime pushes also work when the API runs on several servers / containers.
        services
            .AddSignalR()
            .AddStackExchangeRedis(
                configuration.GetRedisConnectionString(),
                options => options.Configuration.ChannelPrefix = RedisChannel.Literal("erp-signalr"));
    }
}
