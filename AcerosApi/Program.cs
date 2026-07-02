using AcerosApi.Data;
using AcerosApi.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Configuración de Red: Forzar a la API a escuchar en todas las interfaces (Indispensable para la VPN)
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    // Usamos el puerto 5000 que configuramos para el celular
    serverOptions.ListenAnyIP(5000);
});

// CONFIGURAR CORS (Para que el celular no sea bloqueado por seguridad)
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirTodo", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// Registramos el DbHelper una sola vez
builder.Services.AddSingleton<DbHelper>();
//Agregamos el DbContext
builder.Services.AddDbContext<AcerosDbContext>(Options => 
Options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
//Registrar servicio
builder.Services.AddScoped<VentaService>();
builder.Services.AddScoped<SucursalService>();
builder.Services.AddScoped<ClienteService>();
var app = builder.Build();
// ACTIVAR CORS
app.UseCors("PermitirTodo");
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Aceros API V1");
    c.RoutePrefix = "swagger"; // Acceso en http://192.168.100.112
});

// Mantenemos comentada la redirección HTTPS para evitar errores de certificados en la VPN
//app.UseHttpsRedirection();
app.MapControllers();

app.Run();
