using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddAWSService<IAmazonSimpleNotificationService>();

var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI();

app.MapPost("/orders", async (CreateOrderRequest request, IAmazonSimpleNotificationService sns) =>
{
    var order = new
    {
        OrderId = Guid.NewGuid(),
        request.CustomerEmail,
        request.ProductName,
        request.Quantity,
        request.TotalAmount
    };

    await sns.PublishAsync(new PublishRequest
    {
        TopicArn = builder.Configuration["AWS:SnsTopicArn"],
        Message = JsonSerializer.Serialize(order)
    });

    return Results.Accepted(value: new { order.OrderId, Status = "Publicado na fila" });
});

app.Run();

record CreateOrderRequest(string CustomerEmail, string ProductName, int Quantity, decimal TotalAmount);