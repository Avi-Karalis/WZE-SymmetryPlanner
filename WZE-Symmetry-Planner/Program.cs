using DotNetEnv;
using Infrastructure.DependencyInjection;
using Infrastructure.Data;
using Application.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Npgsql;
using WZE_Symmetry_Planner.Controllers;
using Domain.Entities;


string? envFile = null;

foreach (string startDirectory in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
{
    DirectoryInfo? directory = new(startDirectory);

    while (directory is not null)
    {
        string candidate = Path.Combine(directory.FullName, ".env");

        if (File.Exists(candidate))
        {
            envFile = candidate;
            break;
        }

        directory = directory.Parent;
    }

    if (envFile is not null)
    {
        break;
    }
}

if (envFile is not null)
{
    Env.Load(envFile);
}

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string GetRequiredEnvironmentVariable(string name) =>
    Environment.GetEnvironmentVariable(name)
    ?? throw new InvalidOperationException($"The required environment variable '{name}' is not set.");

string databaseTarget = builder.Environment.IsDevelopment()
    ? Environment.GetEnvironmentVariable("DATABASE_TARGET") ?? builder.Configuration["Database:Target"] ?? "Live"
    : "Live";
if (!databaseTarget.Equals("Local", StringComparison.OrdinalIgnoreCase)
    && !databaseTarget.Equals("Live", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException("DATABASE_TARGET must be either 'Local' or 'Live'.");
}

bool useLocalDatabase = databaseTarget.Equals("Local", StringComparison.OrdinalIgnoreCase);
string databaseVariablePrefix = useLocalDatabase ? "LOCALDB_" : "DB_";
string passwordVariable = useLocalDatabase ? "LOCALPOSTGRESPSW" : "POSTGRESPSW";
string connectionString = new NpgsqlConnectionStringBuilder
{
    Host = GetRequiredEnvironmentVariable($"{databaseVariablePrefix}HOST"),
    Port = int.Parse(GetRequiredEnvironmentVariable($"{databaseVariablePrefix}PORT")),
    Database = GetRequiredEnvironmentVariable($"{databaseVariablePrefix}NAME"),
    Username = GetRequiredEnvironmentVariable($"{databaseVariablePrefix}USER"),
    Password = GetRequiredEnvironmentVariable(passwordVariable)
}.ConnectionString;
builder.Configuration["ConnectionStrings:DefaultConnection"] = connectionString;

string jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("JWT_SECRET must be configured.");
if (Encoding.UTF8.GetByteCount(jwtSecret) < 32 || jwtSecret.StartsWith("CHANGE_ME", StringComparison.Ordinal))
    throw new InvalidOperationException("JWT_SECRET must be a non-placeholder value of at least 32 bytes.");
string jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER") ?? builder.Configuration["Jwt:Issuer"] ?? "wze-api";
string jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? builder.Configuration["Jwt:Audience"] ?? "wze-front";
string googleClientId = Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID")
    ?? Environment.GetEnvironmentVariable("NUXT_PUBLIC_GOOGLE_CLIENT_ID")
    ?? builder.Configuration["Google:ClientId"]
    ?? throw new InvalidOperationException("GOOGLE_CLIENT_ID must be configured.");
builder.Configuration["Jwt:Secret"] = jwtSecret;
builder.Configuration["Jwt:Issuer"] = jwtIssuer;
builder.Configuration["Jwt:Audience"] = jwtAudience;
builder.Configuration["Google:ClientId"] = googleClientId;

var allowedOrigins = (Environment.GetEnvironmentVariable("ALLOWED_ORIGINS") ?? "http://localhost:3000")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
allowedOrigins = allowedOrigins
    .Append("https://wze-symmetryplanner-frontend.onrender.com")
    .Append("https://wze-symmetryplanner-kaml.onrender.com")
    .Append("capacitor://localhost")
    .Append("https://localhost")
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => {
        options.TokenValidationParameters = new TokenValidationParameters {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
        options.Events = new JwtBearerEvents {
            OnMessageReceived = context => {
                context.Token = context.Request.Cookies[AuthController.AccessTokenCookieName];
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddAuthorization();

builder.Services.AddAutoMapper(cfg => { }, typeof(MappingProfile));
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddRepositories();
builder.Services.AddControllers().AddJsonOptions(o => {
    o.JsonSerializerOptions.ReferenceHandler =
        ReferenceHandler.IgnoreCycles;
});
builder.Services.AddServices();
builder.Services.AddHttpClient();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options => {
    options.AddPolicy("AllowLocalhost", policy => {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

WebApplication app = builder.Build();

using (IServiceScope scope = app.Services.CreateScope())
{
    ApplicationDbContext context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    context.Database.Migrate();

    if (!context.Units.Any())
    {
        Console.WriteLine("🌱 Seeding initial data...");
        SeedData.Seed(context);
        Console.WriteLine("✅ Initial data seeded successfully.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowLocalhost");
app.Use(async (context, next) => {
    var method = context.Request.Method;
    var isUnsafeMethod = method != HttpMethods.Get
        && method != HttpMethods.Head
        && method != HttpMethods.Options
        && method != HttpMethods.Trace;
    var usesSessionCookie = context.Request.Cookies.ContainsKey(AuthController.AccessTokenCookieName)
        || context.Request.Cookies.ContainsKey("wze_refresh_token");

    if (isUnsafeMethod && usesSessionCookie) {
        var origin = context.Request.Headers["Origin"].ToString();
        if (!allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase)) {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }

    await next();
});
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
