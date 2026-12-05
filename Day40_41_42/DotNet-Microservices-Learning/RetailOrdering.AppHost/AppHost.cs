var builder = DistributedApplication.CreateBuilder(args);

// Register ProductService
var productService = builder.AddDotnetProject(
    "productservice",
    "../ProductService.API/ProductService.API.csproj")
    .WithReplicas(3);

// Register RabbitMQ
var rabbitMq = builder.AddRabbitMQ("messaging")
    .WithManagementPlugin();

// Register OrderService
var orderService = builder.AddDotnetProject(
    "orderservice",
    "../OrderService.API/OrderService.API.csproj")
    .WithReference(productService)
    .WithReference(rabbitMq)
    .WaitFor(rabbitMq);

var inventoryService = builder.AddDotnetProject(
    "inventoryservice",
    "../InventoryService.API/InventoryService.API.csproj")
    .WithReference(rabbitMq)
    .WaitFor(rabbitMq);

// Register API Gateway
var apiGateway = builder.AddDotnetProject(
    "apigateway",
    "../ApiGateway/ApiGateway.csproj")
    .WithReference(productService)
    .WithReference(orderService);

builder.Build().Run();