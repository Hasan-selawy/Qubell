using System.Text.Json.Serialization;
using Qubell.API.Services;
using Qubell.Application;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Context;
using Qubell.Shared.Common;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, config) => config.ReadFrom.Configuration(context.Configuration).WriteTo.Console(formatProvider: System.Globalization.CultureInfo.InvariantCulture));
builder.Services.AddApplicationLayer(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<HttpCurrentTenant>();
builder.Services.AddScoped<ICurrentTenant>(sp => sp.GetRequiredService<HttpCurrentTenant>());
builder.Services.AddScoped<Qubell.Infrastructure.Abstractions.ICurrentTenant>(sp => sp.GetRequiredService<HttpCurrentTenant>());
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddScoped<IOrderSignals, SignalROrderSignals>();
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(o => o.InvalidModelStateResponseFactory = context => new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new ResponseModel<object>(false, null, new("validation.failed", "Invalid request."), context.HttpContext.TraceIdentifier)));
builder.Services.AddApiVersioning().AddMvc();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<QubellDbContext>();
var app = builder.Build();
app.MapControllers();
app.MapHealthChecks("/health", new() { ResponseWriter = async (context, report) => await context.Response.WriteAsJsonAsync(new ResponseModel<object>(report.Status == Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy, new { status = report.Status.ToString() }, null, context.TraceIdentifier), context.RequestAborted) });
if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
app.Run();
public partial class Program;

