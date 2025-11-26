using Microsoft.EntityFrameworkCore;
using examen_3.Data;
using examen_3.Services;
using Microsoft.OpenApi.Models;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// ✅ CONFIGURACIÓN RAILWAY CORRECTA
var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// ✅ CORS COMPLETAMENTE PÚBLICOS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy => policy
            .AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader());
});

// ✅ CONEXIÓN RAILWAY ROBUSTA (COMBINANDO AMBOS ENFOQUES)
var connectionString = GetRailwayConnectionString(builder.Configuration);
Console.WriteLine($"🔗 Conectando a BD...");

builder.Services.AddDbContext<examen_3Context>(options =>
    options.UseNpgsql(connectionString));

// ✅ SERVICIOS HTTP
builder.Services.AddHttpClient();

// ✅ REGISTRO DE SERVICIOS
builder.Services.AddScoped<IProveedorService, ProveedorService>();

// ✅ CONTROLADORES
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = null;
    });

// ✅ SWAGGER
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "API de Análisis de Proveedores",
        Version = "v1",
        Description = "API para análisis de proveedores y órdenes de compra",
        Contact = new OpenApiContact
        {
            Name = "Soporte",
            Email = "soporte@ejemplo.com"
        }
    });
});

var app = builder.Build();

// ✅ MIGRACIONES AUTOMÁTICAS (COMO EL SEGUNDO CÓDIGO QUE SÍ FUNCIONA)
using (var scope = app.Services.CreateScope())
{
    try
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<examen_3Context>();

        Console.WriteLine("🎯 INICIANDO MIGRACIONES...");

        // Verificar conexión
        var canConnect = dbContext.Database.CanConnect();
        Console.WriteLine($"📊 ¿Puede conectar a la BD?: {canConnect}");

        // Obtener migraciones pendientes
        var migraciones = dbContext.Database.GetPendingMigrations();
        Console.WriteLine($"📋 Migraciones pendientes: {migraciones.Count()}");

        foreach (var migracion in migraciones)
        {
            Console.WriteLine($"   - {migracion}");
        }

        // Aplicar migraciones
        dbContext.Database.Migrate();
        Console.WriteLine("✅✅✅ MIGRACIONES APLICADAS CORRECTAMENTE");

        // Verificar tablas creadas
        var tablas = dbContext.Database.SqlQueryRaw<string>(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = 'public'").ToList();

        Console.WriteLine($"📊 Total de tablas creadas: {tablas.Count}");
        foreach (var tabla in tablas)
        {
            Console.WriteLine($"   - {tabla}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌❌❌ ERROR EN MIGRACIONES: {ex.Message}");
        if (ex.InnerException != null)
        {
            Console.WriteLine($"🔍 Detalle interno: {ex.InnerException.Message}");
        }
        // No relanzar la excepción para que la aplicación pueda iniciar
    }
}

// ✅ SWAGGER UI
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "API v1");
    c.RoutePrefix = "swagger";
});

// ✅ CORS
app.UseCors("AllowAll");

app.UseRouting();
app.UseAuthorization();

app.MapControllers();

// ✅ ENDPOINTS DE HEALTH CHECK (IMPORTANTE PARA RAILWAY)
app.MapGet("/", () => Results.Json(new
{
    message = "¡API de Análisis de Proveedores está en línea!",
    status = "OK",
    timestamp = DateTime.UtcNow,
    environment = app.Environment.EnvironmentName
}));

app.MapGet("/health", async (examen_3Context db) =>
{
    try
    {
        var canConnect = await db.Database.CanConnectAsync();
        return Results.Json(new
        {
            status = "Healthy",
            database = canConnect ? "✅ Conectado" : "❌ Error",
            timestamp = DateTime.UtcNow
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new
        {
            status = "Unhealthy",
            error = ex.Message,
            timestamp = DateTime.UtcNow
        }, statusCode: 503);
    }
});

// ✅ MANEJO DE ERRORES GLOBAL
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync(new
        {
            error = "Error interno del servidor",
            message = ex.Message,
            timestamp = DateTime.UtcNow
        });
    }
});

Console.WriteLine($"🚀 Aplicación iniciada en puerto: {port}");
Console.WriteLine($"🌍 Environment: {app.Environment.EnvironmentName}");
Console.WriteLine($"📚 Swagger: /swagger");
Console.WriteLine($"❤️ Health: /health");

app.Run();

// ✅ MÉTODO MEJORADO PARA CONEXIÓN (COMBINA AMBOS ENFOQUES)
static string GetRailwayConnectionString(IConfiguration configuration)
{
    // 1. Primero intentar con DATABASE_URL de Railway
    var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");

    if (!string.IsNullOrEmpty(databaseUrl))
    {
        Console.WriteLine("✅ Usando DATABASE_URL de Railway");
        return ConvertRailwayUrlToConnectionString(databaseUrl);
    }

    // 2. Intentar con variable de entorno tradicional
    var traditionalConnection = Environment.GetEnvironmentVariable("DefaultConnection");
    if (!string.IsNullOrEmpty(traditionalConnection))
    {
        Console.WriteLine("✅ Usando DefaultConnection de variables de entorno");
        return traditionalConnection;
    }

    // 3. Intentar con connection string del contexto (como tu primer código)
    var contextConnection = configuration.GetConnectionString("examen_3Context");
    if (!string.IsNullOrEmpty(contextConnection))
    {
        Console.WriteLine("✅ Usando examen_3Context de appsettings.json");
        return contextConnection;
    }

    // 4. Fallback a desarrollo local
    Console.WriteLine("⚠️ Usando conexión local de desarrollo");
    return "Host=localhost;Database=examen3;Username=postgres;Password=123456;Port=5432";
}

static string ConvertRailwayUrlToConnectionString(string databaseUrl)
{
    try
    {
        // Railway usa formato: postgresql://user:password@host:port/database
        var uri = new Uri(databaseUrl);
        var userInfo = uri.UserInfo.Split(':');

        var connectionBuilder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port,
            Username = userInfo[0],
            Password = userInfo[1],
            Database = uri.AbsolutePath.TrimStart('/'),
            SslMode = SslMode.Require,
            TrustServerCertificate = true,
            Pooling = true,
            Timeout = 30
        };

        return connectionBuilder.ToString();
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException(
            $"❌ Error convirtiendo DATABASE_URL de Railway: {ex.Message}");
    }
}