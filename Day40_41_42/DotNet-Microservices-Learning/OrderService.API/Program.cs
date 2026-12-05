
using OrderService.API.Clients;
using OrderService.API.Messaging;
using OrderService.API.Services;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<
    IOrderService,
    OrderService.API.Services.OrderService>();

builder.Services.AddHttpClient("ProductService", client =>
{
    client.BaseAddress = new Uri("http://productservice");
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddSingleton<ProductServiceClient>();
builder.Services.AddSingleton<RabbitMqConnection>();
builder.Services.AddSingleton<OrderMessagePublisher>();

var app = builder.Build();

var rabbitConnection =
    app.Services.GetRequiredService<RabbitMqConnection>();

await rabbitConnection.GetConnectionAsync();

Console.WriteLine("Successfully connected to RabbitMQ!");

Console.WriteLine(
    $"RabbitMQ URI configured: {!string.IsNullOrWhiteSpace(
        Environment.GetEnvironmentVariable("MESSAGING_URI"))}");

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
