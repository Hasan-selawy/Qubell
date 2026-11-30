using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Qubell.API.Services;
using Qubell.Application;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Context;
using Qubell.Shared.Common;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, config) => config.ReadFrom.Configuration(context.Configuration).MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning).MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Fatal).WriteTo.Console(formatProvider: System.Globalization.CultureInfo.InvariantCulture));
builder.Services.AddApplicationLayer(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IDemoContext, HttpDemoContext>();
builder.Services.AddScoped<HttpCurrentTenant>();
builder.Services.AddScoped<ICurrentTenant>(sp => sp.GetRequiredService<HttpCurrentTenant>());
builder.Services.AddScoped<Qubell.Infrastructure.Abstractions.ICurrentTenant>(sp => sp.GetRequiredService<HttpCurrentTenant>());
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddScoped<IOrderSignals, SignalROrderSignals>();
builder.Services.AddScoped<Qubell.API.Authentication.SessionValidator>();
builder.Services.AddScoped<ICookieSession, Qubell.API.Authentication.CookieSetup>();
builder.Services.AddAuthentication("Cookies").AddCookie(o =>
{
    o.Cookie.Name = "__Host-qubell"; o.Cookie.HttpOnly = true; o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Strict; o.Cookie.Path = "/"; o.SlidingExpiration = false;
    o.EventsType = typeof(Qubell.API.Authentication.SessionValidator);
});
builder.Services.AddAuthorization(o => { foreach (var kind in (string[])["Admin", "Owner", "Branch"]) { o.AddPolicy(kind, p => p.RequireRole(kind)); } });
builder.Services.AddAntiforgery(o => { o.HeaderName = "X-XSRF-TOKEN"; o.Cookie.SecurePolicy = CookieSecurePolicy.Always; o.Cookie.SameSite = SameSiteMode.Strict; });
builder.Services.AddScoped<Qubell.API.Filters.SameOriginFilter>();
builder.Services.AddControllers(o => o.Filters.Add<Qubell.API.Filters.SameOriginFilter>()).AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(o => o.InvalidModelStateResponseFactory = context => new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new ResponseModel<object>(false, null, new("validation.failed", "Invalid request."), context.HttpContext.TraceIdentifier)));
builder.Services.AddApiVersioning(o => o.ApiVersionReader = new Asp.Versioning.UrlSegmentApiVersionReader()).AddMvc();
builder.Services.AddOpenApi();
var generatingContract = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("Qubell");
if (!generatingContract) { dataProtection.PersistKeysToDbContext<QubellDbContext>(); }
var certificateBase64 = builder.Configuration["DataProtection:CertificateBase64"];
if (!generatingContract && !builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing") && string.IsNullOrEmpty(certificateBase64))
{
    throw new InvalidOperationException("DataProtection:CertificateBase64 is required outside Development and Testing.");
}
if (!string.IsNullOrEmpty(certificateBase64))
{
    var certificate = System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(certificateBase64), builder.Configuration["DataProtection:CertificatePassword"]);
    builder.Services.AddSingleton(certificate);
    dataProtection.ProtectKeysWithCertificate(certificate);
}
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
builder.Services.AddSignalR();
builder.Services.AddHealthChecks().AddDbContextCheck<QubellDbContext>();
var app = builder.Build();
app.UseMiddleware<Qubell.API.Middleware.ExceptionHandler>();
app.UseStatusCodePages(async context => await context.HttpContext.Response.WriteAsJsonAsync(new ResponseModel<object>(false, null, new("http.error", "Request could not be completed."), context.HttpContext.TraceIdentifier), context.HttpContext.RequestAborted));
app.UseHsts();
app.UseMiddleware<Qubell.API.Middleware.TenantResolutionMiddleware>();
app.UseRouting();
app.UseAuthentication();
app.UseMiddleware<Qubell.API.Middleware.SecurityHeadersMiddleware>();
app.UseAuthorization();
app.MapControllers();
app.MapHub<Qubell.API.Hubs.OrdersHub>("/hubs/orders");
app.MapHealthChecks("/health", new() { ResponseWriter = async (context, report) => await context.Response.WriteAsJsonAsync(new ResponseModel<object>(report.Status == Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy, new { status = report.Status.ToString() }, null, context.TraceIdentifier), context.RequestAborted) });
if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
app.Run();
public partial class Program;

