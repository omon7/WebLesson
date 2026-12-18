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
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog РёР· РєРѕРЅС„РёРіСѓСЂР°С†РёРё appsettings.json
builder.Host.UseSerilog((context, services, configuration) =>
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services));

builder.Services.AddOptions<StorageOptions>().BindConfiguration("Storage");
builder.Services.AddSingleton<IPhotoStorage, LocalPhotoStorage>();
builder.Services.AddSingleton<IListingNotifier, RealtimeNotifier>();

builder.Services.AddSignalR();
builder.Services.AddMemoryCache();
builder.Services.AddHealthChecks();

// Р—Р°РіРѕР»РѕРІРєРё РѕР±СЂР°С‚РЅРѕРіРѕ РїСЂРѕРєСЃРё (Nginx)
builder.Services.Configure<ForwardedHeadersOptions>(o =>
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

// OutputCache РЅР° 15 СЃРµРєСѓРЅРґ СЃ РІР°СЂРёР°С†РёРµР№ РїРѕ query-РїР°СЂР°РјРµС‚СЂР°Рј Рё С‚РµРіРѕРј СЃР±СЂРѕСЃР°
builder.Services.AddOutputCache(options =>
{
    options.AddPolicy("ListingsPagePolicy", policy =>
        policy.Expire(TimeSpan.FromSeconds(15))
              .SetVaryByQuery("page", "pageSize", "sort", "districtId", "maxPrice")
              .Tag(ListingEndpoints.ListingsCacheTag));
});

// Р¤РѕРЅРѕРІС‹Рµ СЃР»СѓР¶Р±С‹: СЃС‡С‘С‚С‡РёРє СЂР°Р· РІ 30 СЃРµРє Рё РЅРѕС‡РЅР°СЏ СѓР±РѕСЂРєР° С„Р°Р№Р»РѕРІ-СЃРёСЂРѕС‚
builder.Services.AddHostedService<StatsBroadcaster>();
builder.Services.AddHostedService<OrphanPhotosCleaner>();

builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SQLite: СЃС‚СЂРѕРєР° РїРѕРґРєР»СЋС‡РµРЅРёСЏ РёР· РЅР°СЃС‚СЂРѕРµРє РёР»Рё Р»РѕРєР°Р»СЊРЅС‹Р№ С„Р°Р№Р» РїРѕ СѓРјРѕР»С‡Р°РЅРёСЋ
var connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=listings.db";
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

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

// ProblemDetails Рё РіР»РѕР±Р°Р»СЊРЅС‹Р№ РѕР±СЂР°Р±РѕС‚С‡РёРє РѕС€РёР±РѕРє
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// CORS СЃ AllowCredentials() РґР»СЏ SignalR
var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(origins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()));

// JWT settings СЃ РїСЂРѕРІРµСЂРєРѕР№ РїСЂРё СЃС‚Р°СЂС‚Рµ
builder.Services.AddOptions<JwtOptions>()
    .BindConfiguration("Jwt")
    .ValidateDataAnnotations()
    .ValidateOnStart();

var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();

builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<TokenService>();

// JWT authentication (РІРєР»СЋС‡Р°СЏ С‡С‚РµРЅРёРµ access_token РёР· query РґР»СЏ SignalR /hubs)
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

// РЎРђРњР«Рњ РџР•Р Р’Р«Рњ, РґРѕ UseExceptionHandler
app.UseForwardedHeaders();

// РњРёРіСЂР°С†РёРё РїСЂРё СЃС‚Р°СЂС‚Рµ вЂ” С‚РѕР»СЊРєРѕ РµСЃР»Рё РІРєР»СЋС‡РµРЅРѕ (РЅР° СЃРµСЂРІРµСЂРµ вЂ” РґР°, РІ С‚РµСЃС‚Р°С… вЂ” РЅРµС‚)
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

// Р Р°Р·РґР°С‡Р° Р·Р°РіСЂСѓР¶РµРЅРЅС‹С… С„РѕС‚РѕРіСЂР°С„РёР№ РёР· РїР°РїРєРё StorageOptions
var uploads = app.Services.GetRequiredService<IOptions<StorageOptions>>().Value.GetFullPath(app.Environment);
Directory.CreateDirectory(uploads);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploads),
    RequestPath = "/uploads",
});

// РћР±СЂР°Р±РѕС‚РєР° РѕС€РёР±РѕРє
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseCors();
app.UseOutputCache();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();
}

app.MapAuthEndpoints();
app.MapListingEndpoints();
app.MapDistrictEndpoints();
app.MapHub<ListingsHub>("/hubs/listings");
app.MapHealthChecks("/api/health");
if (app.Environment.IsDevelopment())
{
    app.MapPost("/api/dev/seed", async (AppDbContext db, int count = 100_000) =>
    {
        var districtIds = await db.Districts.Select(d => d.Id).ToListAsync();
        var ownerId = await db.Users.Select(u => (int?)u.Id).FirstOrDefaultAsync();
        var rnd = new Random(42);
        db.ChangeTracker.AutoDetectChangesEnabled = false;

        for (var done = 0; done < count; done += 5000)
        {
            var batch = Enumerable.Range(done, Math.Min(5000, count - done)).Select(i => new Listing
            {
                Title = $"РўРµСЃС‚РѕРІР°СЏ РєРІР°СЂС‚РёСЂР° {i}",
                Price = rnd.Next(20_000, 200_000),
                Rooms = rnd.Next(1, 6),
                DistrictId = districtIds[rnd.Next(districtIds.Count)],
                OwnerId = ownerId,
                CreatedAt = DateTime.UtcNow.AddMinutes(-i),
            });
            db.Listings.AddRange(batch);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
        }
        return TypedResults.Ok(new { added = count });
    });
}

app.Run();

public partial class Program { }
