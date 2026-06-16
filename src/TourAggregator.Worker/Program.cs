using TourAggregator.Application;
using TourAggregator.Infrastructure;
using TourAggregator.Integration.Vostok;
using TourAggregator.Integration.Vpoxod;
using TourAggregator.Integration.TurclubPik;
using TourAggregator.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddVpoxodIntegration(builder.Configuration);
builder.Services.AddVostokIntegration(builder.Configuration);
builder.Services.AddTurclubPikIntegration(builder.Configuration);
builder.Services.AddHostedService<TourSyncWorker>();

var host = builder.Build();
host.Run();
