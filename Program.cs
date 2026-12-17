using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using TurnoLibre.Data;
using TurnoLibre.Hubs;
using TurnoLibre.Models;
using TurnoLibre.Services;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken"); 

builder.Services.Configure<NegocioOpciones>(builder.Configuration.GetSection("Negocio"));

builder.Services.AddSingleton<IBloqueoHorasService, BloqueoHorasService>();
builder.Services.AddSingleton<IDisponibilidadNotificador, DisponibilidadNotificador>();
builder.Services.AddHostedService<LimpiezaBloqueosHostedService>();

var cadena = builder.Configuration.GetConnectionString("BDTURNOLIBRE")
             ?? throw new InvalidOperationException("Falta la cadena de conexión BDTURNOLIBRE.");
builder.Services.AddSingleton(new ConexionSql(cadena));
builder.Services.AddScoped<IUsuarioRepository, UsuarioSqlRepository>();
builder.Services.AddScoped<ICanchaRepository, CanchaSqlRepository>();
builder.Services.AddScoped<IReservaRepository, ReservaSqlRepository>();
builder.Services.AddScoped<IReporteRepository, ReporteSqlRepository>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccessDenied";
        o.ExpireTimeSpan = TimeSpan.FromHours(2);
        o.SlidingExpiration = true;
        o.Cookie.HttpOnly = true;
        o.Cookie.Name = "TurnoLibre.Auth";
    });
builder.Services.AddAuthorization();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromMinutes(60);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
    o.Cookie.Name = "TurnoLibre.Session";
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapHub<DisponibilidadHub>("/hubs/disponibilidad");

using (var scope = app.Services.CreateScope())
{
    var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Seeder");
    try { DbSeeder.Inicializar(scope.ServiceProvider.GetRequiredService<IUsuarioRepository>()); }
    catch (Exception ex) { log.LogError(ex, "No se pudo inicializar la base de datos. Verifique la cadena de conexión y el script SQL."); }
}

app.Run();
