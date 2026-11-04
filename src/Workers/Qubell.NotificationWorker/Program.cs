using Qubell.Application;
using Qubell.Application.Services.Abstractions;
using Qubell.NotificationWorker.Services;
using Qubell.NotificationWorker.Workers;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddApplicationLayer(builder.Configuration);
builder.Services.AddSingleton<IOrderSignals, NoOpOrderSignals>();
builder.Services.AddSingleton<OutboxWakeSignal>();
builder.Services.AddHostedService<OutboxListener>();
builder.Services.AddHostedService<OutboxWorker>();

var host = builder.Build();
host.Run();
