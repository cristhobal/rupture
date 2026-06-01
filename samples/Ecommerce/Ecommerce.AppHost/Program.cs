using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("ecommerce");

var redis = builder.AddRedis("redis");
var rabbitMq = builder.AddRabbitMQ("rabbitmq");

var orders = builder.AddProject<Projects.Orders_Api>("orders-api")
    .WithReference(postgres);

var inventory = builder.AddProject<Projects.Inventory_Api>("inventory-api")
    .WithReference(postgres);

var payments = builder.AddProject<Projects.Payments_Api>("payments-api");

builder.AddProject<Projects.Notifications_Worker>("notifications-worker")
    .WithReference(postgres)
    .WithReference(rabbitMq);

builder.AddProject<Projects.Gateway_Api>("gateway-api")
    .WithReference(orders)
    .WithReference(inventory)
    .WithReference(payments)
    .WithReference(redis)
    .WithExternalHttpEndpoints();

builder.Build().Run();
