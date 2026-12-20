using Microsoft.EntityFrameworkCore;
using Socios.Application.Interfaces;
using Socios.Infrastructure.Context;
using Socios.Infrastructure.Repositories;
using Socios.Infrastructure.Pdf;
using Microsoft.AspNetCore.Authentication;
using Nichos.Infrastructure.Repositories;
using Socios.Api.Authentication;
using Socios.Api.Middleware;
using Socios.Application.UseCases.Codeudores;
using Socios.Application.UseCases.Empleados;
using Socios.Application.UseCases.Entidades;
using Socios.Application.UseCases.Nichos;
using Socios.Application.UseCases.Proveedores;
using Socios.Application.UseCases.Prestaciones;
using Socios.Application.UseCases.Colaboradores;
using Socios.Application.UseCases.Socios;
using Socios.Application.UseCases.ConfiguracionCuotas;
using Socios.Application.UseCases.Cuotas;
using Socios.Application.UseCases.Pagos;
using Socios.Application.UseCases.CajaDiaria;
using Socios.Application.UseCases.CierresContables;
using Socios.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

#region DbContext - Configuracion por entorno

var configuration = builder.Configuration;

var environment = configuration["Environment"];

string dbConnectionString;

if (environment == "Development")
{
    // PostgreSQL local
    dbConnectionString = configuration.GetConnectionString("CJR_Socios") 
        ?? throw new InvalidOperationException("Connection string 'PostgreLocal' no encontrada");
    Console.WriteLine("[Development] Usando PostgreSQL local");
}
else if (environment == "Staging")
{
    // Supabase para Staging
    dbConnectionString = configuration.GetConnectionString("Supabase_Staging") 
        ?? throw new InvalidOperationException("Connection string 'Supabase_Staging' no encontrada");
    Console.WriteLine("[Staging] Usando Supabase");
}
else
{
    // Azure PostgreSQL para Producci�n
    dbConnectionString = configuration.GetConnectionString("Azure_Production") 
        ?? throw new InvalidOperationException("Connection string 'Azure_Production' no encontrada");
    Console.WriteLine("[Production] Usando Azure PostgreSQL");
}

builder.Services.AddDbContext<SociosDbContext>(options =>
    options.UseNpgsql(dbConnectionString));

#endregion

#region Inyecciones de dependencias

// Repositorios (uno por entidad, cada uno se ocupa solo de su tabla)
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<ICiudadRepository, CiudadRepository>();
builder.Services.AddScoped<ISocioRepository, SocioRepository>();
builder.Services.AddScoped<IEntidadRepository, EntidadRepository>();
builder.Services.AddScoped<IEntidadTipoRepository, EntidadTipoRepository>();
builder.Services.AddScoped<IContactoRepository, ContactoRepository>();
builder.Services.AddScoped<ITipoEntidadRepository, TipoEntidadRepository>();
builder.Services.AddScoped<IObraSocialRepository, ObraSocialRepository>();
builder.Services.AddScoped<ICodeudorRepository, CodeudorRepository>();
builder.Services.AddScoped<IEntidadBajaRepository, EntidadBajaRepository>();
builder.Services.AddScoped<ISocioReingresoRepository, SocioReingresoRepository>();
builder.Services.AddScoped<INichoRepository, NichoRepository>();
builder.Services.AddScoped<IProveedorRepository, ProveedorRepository>();
builder.Services.AddScoped<IPrestacionRepository, PrestacionRepository>();
builder.Services.AddScoped<IEmpleadoRepository, EmpleadoRepository>();
builder.Services.AddScoped<IColaboradorRepository, ColaboradorRepository>();
builder.Services.AddScoped<ITipoCuotaRepository, TipoCuotaRepository>();
builder.Services.AddScoped<ITipoPlanRepository, TipoPlanRepository>();
builder.Services.AddScoped<IAuditoriaEdadTopeRepository, AuditoriaEdadTopeRepository>();
builder.Services.AddScoped<IAuditoriaImporteCuotaRepository, AuditoriaImporteCuotaRepository>();
builder.Services.AddScoped<ICuotaRepository, CuotaRepository>();
builder.Services.AddScoped<IMovimientosEntidadRepository, MovimientosEntidadRepository>();
builder.Services.AddScoped<ISocioEstadoCuentaRepository, SocioEstadoCuentaRepository>();
builder.Services.AddScoped<IMovimientosCajaRepository, MovimientosCajaRepository>();

// Comprobantes de cuotas en PDF (QuestPDF). Encabezado/leyenda opcionales en la sección
// "Comprobante" del appsettings; si no están, se usan los datos del Centro.
builder.Services.Configure<ComprobanteOpciones>(builder.Configuration.GetSection("Comprobante"));
builder.Services.AddSingleton<IComprobanteCuotaPdf, ComprobanteCuotaPdf>();
builder.Services.AddSingleton<IInformeSociosPdf, InformeSociosPdf>();
builder.Services.AddSingleton<IInformeMovimientosSociosPdf, InformeMovimientosSociosPdf>();
builder.Services.AddSingleton<IInformeMovimientosEntidadPdf, InformeMovimientosEntidadPdf>();
builder.Services.AddSingleton<IEstadoCuentaSocioPdf, EstadoCuentaSocioPdf>();
builder.Services.AddSingleton<IInformeMovimientosCajaPdf, InformeMovimientosCajaPdf>();
builder.Services.AddSingleton<IInformeTotalesCajaPdf, InformeTotalesCajaPdf>();
builder.Services.AddSingleton<IInformeDeudasPdf, InformeDeudasPdf>();
builder.Services.AddSingleton<IInformeCasaVelatoriaPdf, InformeCasaVelatoriaPdf>();
builder.Services.AddSingleton<IInformeAuditoriaCuotasPdf, InformeAuditoriaCuotasPdf>();
builder.Services.AddSingleton<IComprobantePagoPdf, ComprobantePagoPdf>();
builder.Services.AddSingleton<IComprobanteTransferenciaPdf, ComprobanteTransferenciaPdf>();
builder.Services.AddSingleton<IComprobanteMovimientoPdf, ComprobanteMovimientoPdf>();

// Caja: movimientos, caja diaria, métodos de pago, cuentas y detalles de movimiento.
builder.Services.AddScoped<ICajaRepository, CajaRepository>();
builder.Services.AddScoped<IEstadoCajaDiariaRepository, EstadoCajaDiariaRepository>();
builder.Services.AddScoped<IMetodoPagoRepository, MetodoPagoRepository>();
builder.Services.AddScoped<ICuentaRepository, CuentaRepository>();
builder.Services.AddScoped<IDetalleMovimientoRepository, DetalleMovimientoRepository>();
builder.Services.AddScoped<IMovimientoPrestacionRepository, MovimientoPrestacionRepository>();
builder.Services.AddScoped<ICierreContableRepository, CierreContableRepository>();

// Unidad de trabajo (dueña de la transacción) y casos de uso (orquestan la lógica)
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IEntidadUseCase, EntidadUseCase>();
builder.Services.AddScoped<ICodeudorUseCase, CodeudorUseCase>();
builder.Services.AddScoped<IProveedorUseCase, ProveedorUseCase>();
builder.Services.AddScoped<IPrestacionUseCase, PrestacionUseCase>();
builder.Services.AddScoped<INichoUseCase, NichoUseCase>();
builder.Services.AddScoped<IColaboradorUseCase, ColaboradorUseCase>();
builder.Services.AddScoped<IEmpleadoUseCase, EmpleadoUseCase>();
builder.Services.AddScoped<Socios.Application.UseCases.Usuarios.IUsuarioUseCase, Socios.Application.UseCases.Usuarios.UsuarioUseCase>();
builder.Services.AddScoped<IConfiguracionCuotaUseCase, ConfiguracionCuotaUseCase>();
builder.Services.AddScoped<ICuotaUseCase, CuotaUseCase>();
builder.Services.AddScoped<ISocioUseCase, SocioUseCase>();
builder.Services.AddScoped<ISocioReingresoUseCase, SocioReingresoUseCase>();
builder.Services.AddScoped<IPagoCuotaUseCase, PagoCuotaUseCase>();
builder.Services.AddScoped<ICajaDiariaUseCase, CajaDiariaUseCase>();
builder.Services.AddScoped<IMovimientoCajaUseCase, MovimientoCajaUseCase>();
builder.Services.AddScoped<ICierreContableUseCase, CierreContableUseCase>();

#endregion

#region Authentication - Basic Auth

builder.Services.AddAuthentication("BasicAuthentication")
    .AddScheme<AuthenticationSchemeOptions, BasicAuthenticationHandler>("BasicAuthentication", null);

#endregion

// Autorización por rol: CONSULTOR solo accede a la sección de informes (ver Politicas).
builder.Services.AddAuthorization(Politicas.Configurar);
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationMiddlewareResultHandler, RespuestaAutorizacionHandler>();

var app = builder.Build();

// Middleware de manejo de errores: va primero (lo más "afuera") para atrapar
// cualquier excepción que ocurra más adentro y devolver una respuesta prolija.
app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
