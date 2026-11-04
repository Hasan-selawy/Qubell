using Qubell.Application;
using Qubell.Application.Services.Abstractions;
using Qubell.MaintenanceWorker.Jobs;
using Qubell.MaintenanceWorker.Services;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddApplicationLayer(builder.Configuration);
builder.Services.AddSingleton<IOrderSignals, NoOpOrderSignals>();
builder.Services.AddHostedService<CleanupJob>();

var host = builder.Build();
host.Run();
