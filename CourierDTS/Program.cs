using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Identity.Web;
using CourierDTS.Auth;
using CourierDTS.Data;
using NLog;
using NLog.Web;
using SqlKata.Compilers;
using SqlKata.Execution;

var logger = LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();
logger.Debug("Starting up CourierDTS");

// Dapper'ın DateOnly (ör. User.DateOfBirth) alanlarını okuyabilmesi için - ilk
// sorgudan önce, uygulama genelinde bir kere kayıt edilmesi yeterli.
Dapper.SqlMapper.AddTypeHandler(new CourierDTS.Data.DateOnlyTypeHandler());

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Logging.ClearProviders();
    builder.Host.UseNLog();

    // Add services to the container.
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));

    builder.Services.AddControllers()
        .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    builder.Services.AddSingleton<IDbConnectionFactory, NpgsqlConnectionFactory>();
    builder.Services.AddScoped(sp =>
    {
        var connectionFactory = sp.GetRequiredService<IDbConnectionFactory>();
        var connection = connectionFactory.CreateOpenConnection();
        return new QueryFactory(connection, new PostgresCompiler());
    });

    // Repository pattern yerine MediatR: her endpoint'in iş mantığı ve Dapper/SqlKata
    // sorguları kendi Handler sınıfında izole (bkz. Features/ klasörü). Controller
    // sadece HTTP <-> Command/Query çevirisi yapıyor.
    builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

    // KVKK: ham GPS konum kayıtları 90 gün sonunda otomatik silinir.
    builder.Services.AddHostedService<TelemetryRetentionService>();

    // Frontend henüz hangi adreste çalışacak netleşmedi - şimdilik her origin'e izin
    // veriyoruz, üretime geçerken belirli adres(ler)e kısıtlanmalı.
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowFrontend", policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        });
    });

    var app = builder.Build();

    await DbSchemaInitializer.ApplyAsync(
        app.Services.GetRequiredService<IDbConnectionFactory>(),
        app.Services.GetRequiredService<ILogger<Program>>());

    // Configure the HTTP request pipeline.

    // Sadece geliştirme ortamında açık - API şemasını (endpoint/DTO listesini)
    // canlıda dışarı sızdırmamak için.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();

    app.UseCors("AllowFrontend");

    // GEÇİCİ: Azure AD henüz gerçek değerlerle kurulmadığı için [Authorize] (JWT)
    // devre dışı bırakıldı, onun yerine ilkel, rol bazlı bir oturum tokeni kontrolü var.
    // TODO: Baş mühendis Azure AD'yi kurunca bu middleware kaldırılıp
    // ApiController'daki [Authorize] satırı geri açılmalı.
    app.Use(async (context, next) =>
    {
        var path = context.Request.Path.Value ?? string.Empty;
        var method = context.Request.Method;

        // Admin paneline özel: kurye yönetimi, paket oluşturma/listeleme,
        // konum ekleme/güncelleme/silme (okuma - GET /api/locations - herkese açık kalıyor).
        var requiresAdmin =
            path == "/api/admins" ||
            path.StartsWith("/api/admins/") ||
            path == "/api/couriers" ||
            path.StartsWith("/api/couriers/") ||
            (path == "/api/packages" && (method == "GET" || method == "POST")) ||
            (path.StartsWith("/api/packages/") && !path.StartsWith("/api/packages/mypackages") && !path.StartsWith("/api/packages/syncactions")) ||
            (path == "/api/locations" && method == "POST") ||
            (path.StartsWith("/api/locations/") && (method == "PUT" || method == "DELETE")) ||
            path == "/api/vehicles" ||
            path.StartsWith("/api/vehicles/") ||
            path == "/api/dashboard" ||
            path == "/api/telemetry" ||
            path == "/api/packagehistories" ||
            path == "/api/journeys";

        // Kurye mobil uygulamasına/simulator-bot'a özel.
        var requiresCourier =
            path == "/api/packages/mypackages" ||
            path == "/api/packages/syncactions" ||
            path == "/api/journeys/start" ||
            (path.StartsWith("/api/journeys/") && (path.EndsWith("/complete") || path.EndsWith("/cancel") || path.EndsWith("/replan"))) ||
            path == "/api/telemetry/batch" ||
            path == "/api/courier/active" ||
            (path.StartsWith("/api/locations/") && path.EndsWith("/checkin")) ||
            path == "/api/courier/vehicles" ||
            path == "/api/courier/active-vehicle";

        if (requiresAdmin || requiresCourier)
        {
            var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
            var token = authHeader != null && authHeader.StartsWith("Bearer ")
                ? authHeader["Bearer ".Length..]
                : null;

            // Kurye-korumalı rotalarda admin token'ı da kabul ediliyor - "kriz anında
            // kurye adına manuel müdahale" (3. Kullanıcı Rolleri ve Yetkiler) için.
            // Admin-korumalı rotalarda ise sadece admin geçerli.
            var isAuthorized = requiresAdmin
                ? SessionStore.IsValidForRole(token, "admin")
                : SessionStore.IsValidForAnyRole(token, "courier", "admin");

            if (!isAuthorized)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsync("Giriş yapmanız gerekiyor.");
                return;
            }
        }

        await next();
    });

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    logger.Error(ex, "Program stopped due to exception");
    throw;
}
finally
{
    LogManager.Shutdown();
}
