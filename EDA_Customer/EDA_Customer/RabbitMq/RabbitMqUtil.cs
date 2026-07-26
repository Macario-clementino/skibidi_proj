using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Text.Json.Nodes;
using EDA_Customer.Data;
using EDA_Customer.Model;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;


namespace EDA_Customer.RabbitMq;

public class RabbitMqUtil : IRabbitMqUtil
{
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public RabbitMqUtil(IServiceScopeFactory serviceScopeFactory)
    {
        _serviceScopeFactory = serviceScopeFactory;
    }
    
    public async Task PublishMessageQueue(string routingKey, string eventData)
    {
        var factory = new ConnectionFactory()
        {
            HostName = "localhost",
            UserName = "guest",
            Password = "guest",
        };

        using var conn = await factory.CreateConnectionAsync();
        using var channel = await conn.CreateChannelAsync();

        var body = Encoding.UTF8.GetBytes(eventData);
        
        await channel.BasicPublishAsync(
            exchange: "topic.exchange",
            routingKey: routingKey,
            mandatory: false,
            body: body
        );
    }


    public async Task ListenMessageQueue(IChannel channel, string routingKey, CancellationToken  cancellationToken)
    {

        var consumererism = new AsyncEventingBasicConsumer(channel);

        consumererism.ReceivedAsync += async (model, ea) =>
        {
            var body = Encoding.UTF8.GetString(ea.Body.ToArray());
            
            await ParseInventoryProductMessage(body, ea, cancellationToken);
        };

        channel.BasicConsumeAsync(queue: "inventory.product", autoAck: true, consumer: consumererism);

        await Task.CompletedTask;
    }
    
    
    private async Task ParseInventoryProductMessage(string message, BasicDeliverEventArgs ea, CancellationToken cancellationToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var customerDbContext = scope.ServiceProvider.GetRequiredService<CustomerDbContext>();
        
        var data = JsonNode.Parse(message);
        var type = ea.RoutingKey;
        if (type == "inventory.product")
        {
            var guideValue = Guid.Parse(data["ProductId"]?.GetValue<string>() ?? string.Empty);
            
            var product = await customerDbContext 
                .Products
                .FirstOrDefaultAsync(a => a.ProductId == guideValue, cancellationToken);

            if (product != null)
            {
                product.Name = data["Name"]?.GetValue<string>() ?? string.Empty;
                product.Quantity = data["Quantity"]?.GetValue<int>() ?? 0;
            }
            else
            {
                await customerDbContext.Products.AddAsync(new Product
                {
                    Id = data["Id"]?.GetValue<int>() ?? 0,
                    ProductId = guideValue,
                    Name = data["Name"]?.GetValue<string>() ?? string.Empty,
                    Quantity = data["Quantity"]?.GetValue<int>() ?? 0,
                }, cancellationToken);
            }

            await customerDbContext.SaveChangesAsync(cancellationToken);
            
            await Task.Delay(new Random().Next(1, 3) * 1000, cancellationToken);
        }
    }
    
    
}