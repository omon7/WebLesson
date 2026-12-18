using System.Text;
using System.Text.Json;

using FluentValidation;

using ListingsApi.Auth;
using ListingsApi.Background;
using ListingsApi.Data;
using ListingsApi.Data.Entities;
using ListingsApi.Endpoints;
using ListingsApi.Errors;
using ListingsApi.Hubs;
using ListingsApi.Services;
using ListingsApi.Validators;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog из конфигурации appsettings.json
builder.Host.UseSerilog((context, services, configuration) =>
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services));

builder.Services.AddSingleton<IPhotoStorage, LocalPhotoStorage>();
builder.Services.AddSingleton<IListingNotifier, RealtimeNotifier>();

builder.Services.AddSignalR();
builder.Services.AddMemoryCache();

// OutputCache на 15 секунд с вариацией по query-параметрам и тегом сброса
builder.Services.AddOutputCache(options =>
{
    options.AddPolicy("ListingsPagePolicy", policy =>
        policy.Expire(TimeSpan.FromSeconds(15))
              .SetVaryByQuery("page", "pageSize", "sort", "districtId", "maxPrice")
              .Tag(ListingEndpoints.ListingsCacheTag));
});

// Фоновые службы: счётчик раз в 30 сек и ночная уборка файлов-сирот
builder.Services.AddHostedService<StatsBroadcaster>();
builder.Services.AddHostedService<OrphanPhotosCleaner>();

builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=listings.db"));

// Services
builder.Services.AddScoped<ListingService>();
builder.Services.AddScoped<DistrictService>();
builder.Services.AddScoped<AuthService>();

// FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

ValidatorOptions.Global.PropertyNameResolver =
    (type, member, expression) =>
        member is null
            ? null
            : JsonNamingPolicy.CamelCase.ConvertName(member.Name);

// ProblemDetails и глобальный обработчик ошибок
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// CORS с AllowCredentials() для SignalR
var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(origins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()));

// JWT settings с проверкой при старте
builder.Services.AddOptions<JwtOptions>()
    .BindConfiguration("Jwt")
    .ValidateDataAnnotations()
    .ValidateOnStart();

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();

builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<TokenService>();

// JWT authentication (включая чтение access_token из query для SignalR /hubs)
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;

        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,

            ValidateAudience = true,
            ValidAudience = jwt.Audience,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt.Key))
        };

        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseStaticFiles();

// Обработка ошибок
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseCors();
app.UseOutputCache();

app.UseAuthentication();
app.UseAuthorization();

app.UseSwagger();
app.UseSwaggerUI();

app.MapOpenApi();

app.MapAuthEndpoints();
app.MapListingEndpoints();
app.MapDistrictEndpoints();
app.MapHub<ListingsHub>("/hubs/listings");

app.Run();

public partial class Program { }
