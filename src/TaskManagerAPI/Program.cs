using System.Reflection;
using System.Text;
using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Events;
using TaskManagerAPI.Data;
using TaskManagerAPI.Helpers;
using TaskManagerAPI.Middlewares;
using TaskManagerAPI.Repositories;
using TaskManagerAPI.Repositories.Interfaces;
using TaskManagerAPI.Services;
using TaskManagerAPI.Services.Interfaces;

// =========================================================
// Bootstrap Serilog
// =========================================================
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File("logs/taskmanager-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Iniciando TaskManager API...");

    var builder = WebApplication.CreateBuilder(args);

    // =========================================================
    // Serilog como proveedor de logging
    // =========================================================
    builder.Host.UseSerilog();

    // =========================================================
    // Base de Datos — MySQL via Pomelo
    // =========================================================
    var connStr = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Cadena de conexión 'DefaultConnection' no configurada.");

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseMySql(connStr, ServerVersion.AutoDetect(connStr),
            mysqlOptions => mysqlOptions.EnableRetryOnFailure(3))
    );

    // =========================================================
    // JWT Authentication
    // =========================================================
    var jwtSection = builder.Configuration.GetSection("JwtSettings");
    var secretKey  = jwtSection["SecretKey"] ?? throw new InvalidOperationException("JwtSettings:SecretKey no configurada.");

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = jwtSection["Issuer"],
            ValidAudience            = jwtSection["Audience"],
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ClockSkew                = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = ctx =>
            {
                ctx.HandleResponse();
                ctx.Response.StatusCode  = 401;
                ctx.Response.ContentType = "application/json";
                return ctx.Response.WriteAsync(
                    "{\"success\":false,\"message\":\"No autorizado. Proporcione un token JWT válido.\"}");
            },
            OnForbidden = ctx =>
            {
                ctx.Response.StatusCode  = 403;
                ctx.Response.ContentType = "application/json";
                return ctx.Response.WriteAsync(
                    "{\"success\":false,\"message\":\"Acceso denegado. No tienes permisos suficientes.\"}");
            }
        };
    });

    builder.Services.AddAuthorization();

    // =========================================================
    // Rate Limiting
    // =========================================================
    builder.Services.AddMemoryCache();
    builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimiting"));
    builder.Services.AddInMemoryRateLimiting();
    builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

    // =========================================================
    // Health Checks
    // =========================================================
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<AppDbContext>("database");

    // =========================================================
    // Inyección de Dependencias
    // =========================================================
    builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
    builder.Services.AddScoped<ITareaRepository,   TareaRepository>();
    builder.Services.AddScoped<IAuthService,       AuthService>();
    builder.Services.AddScoped<ITareaService,      TareaService>();
    builder.Services.AddScoped<IUsuarioService,    UsuarioService>();
    builder.Services.AddScoped<JwtHelper>();

    // =========================================================
    // Controllers + validación automática de modelos
    // =========================================================
    builder.Services.AddControllers()
        .ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = ctx =>
            {
                var errores = ctx.ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage);
                return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new
                {
                    success = false,
                    message = "Datos de entrada inválidos.",
                    errors  = errores
                });
            };
        });

    // =========================================================
    // Swagger / OpenAPI
    // =========================================================
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo
        {
            Title       = "TaskManager API",
            Version     = "v1",
            Description = "API RESTful para gestión de tareas y usuarios con JWT, roles y MySQL.",
            Contact     = new OpenApiContact { Name = "Tu Nombre", Email = "tu@email.com" },
            License     = new OpenApiLicense { Name = "MIT" }
        });

        // Incluir comentarios XML para Swagger
        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath)) c.IncludeXmlComments(xmlPath);

        // Soporte para JWT Bearer en Swagger UI
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name         = "Authorization",
            Type         = SecuritySchemeType.Http,
            Scheme       = "Bearer",
            BearerFormat = "JWT",
            In           = ParameterLocation.Header,
            Description  = "Ingresa el token JWT: Bearer {tu_token}"
        });

        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                },
                Array.Empty<string>()
            }
        });
    });

    // =========================================================
    // CORS (ajustar orígenes en producción)
    // =========================================================
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowAll", policy =>
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
    });

    // =========================================================
    // Construir la aplicación
    // =========================================================
    var app = builder.Build();

    // --- Middleware Pipeline ---
    app.UseMiddleware<GlobalExceptionMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "TaskManager API v1");
            c.RoutePrefix = "swagger";
        });
    }

    app.UseSerilogRequestLogging();
    app.UseIpRateLimiting();
    app.UseCors("AllowAll");
    app.UseHttpsRedirection();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    // Health check endpoint
    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = async (ctx, report) =>
        {
            ctx.Response.ContentType = "application/json";
            var result = System.Text.Json.JsonSerializer.Serialize(new
            {
                status  = report.Status.ToString(),
                checks  = report.Entries.Select(e => new { name = e.Key, status = e.Value.Status.ToString() }),
                duration = report.TotalDuration
            });
            await ctx.Response.WriteAsync(result);
        }
    });

    // Aplicar migraciones automáticamente al iniciar (desarrollo)
    if (app.Environment.IsDevelopment())
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        Log.Information("Migraciones aplicadas correctamente.");
    }

    Log.Information("TaskManager API iniciada. Swagger en /swagger");
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "La aplicación falló al iniciar.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
