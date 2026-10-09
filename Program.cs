using CoffeeNChill.Functions.Properties.Interfaces;
using CoffeeNChill.Functions.Properties.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

var connectionString = builder.Configuration["AzureWebJobsStorage"] ?? "UseDevelopmentStorage=true";

// Table storage (menu items)
builder.Services.AddSingleton<ITableStorageService>(_ => new TableStorageService(connectionString));

// File share storage (staff documents)
builder.Services.AddSingleton<IFileStorageService>(_ => new FileStorageService(connectionString));

// Queue storage (order-processing-queue producer)
builder.Services.AddSingleton<IQueueStorageService>(_ => new QueueStorageService(connectionString));

builder.Build().Run();
