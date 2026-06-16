using TourAggregator.Application;
using TourAggregator.Bootstrap.Configuration;
using TourAggregator.Infrastructure;
using TourAggregator.Integration.TurclubPik;
using TourAggregator.Integration.Vostok;
using TourAggregator.Integration.Vpoxod;
using TourAggregator.Worker;

var builder = Host.CreateApplicationBuilder(args);

var workerSettings = builder.Configuration.GetSectionNotNull<WorkerSettings>(WorkerSettings.SectionName);
builder.Services.AddSingleton(workerSettings);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddVpoxodIntegration(builder.Configuration);
builder.Services.AddVostokIntegration(builder.Configuration);
builder.Services.AddTurclubPikIntegration(builder.Configuration);
builder.Services.AddHostedService<TourSyncWorker>();

var host = builder.Build();
host.Run();
