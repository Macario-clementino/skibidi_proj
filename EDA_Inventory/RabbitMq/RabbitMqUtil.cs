using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EDA_Inventory.Data;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace EDA_Inventory.RabbitMq;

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
    

    public async Task ListenMessageQueue(IChannel channel, string routingKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            
            Console.WriteLine(" [x]Received: {0}", message);
            
            await ParseCustomerMessageFromTopic(message, ea, cancellationToken);
        };
        channel.BasicConsumeAsync(routingKey,true,consumer);
        
        await Task.CompletedTask;
    }

    private async Task ParseCustomerMessageFromTopic(string message, BasicDeliverEventArgs ea, CancellationToken cancellationToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var productDbCOntext = scope.ServiceProvider.GetRequiredService<ProductDbContext>();
        var data = JsonNode.Parse(message);
        var type = ea.RoutingKey;
        if (type == "inventory.customer")
        {
            var guideValue = Guid.Parse(data["ProductdId"]?.GetValue<string>());
            
            var product = await productDbCOntext.Products.FirstAsync(a => a.ProductId == guideValue, cancellationToken);

            var itemsBought = data["TotalBought"]?.GetValue<int>() ?? 0;
            var currInHand = product.Quantity;
            
            if (itemsBought <= currInHand)
            {
                var grandTotal = currInHand - itemsBought;
                product.Quantity = (int)grandTotal;
                await productDbCOntext.SaveChangesAsync(cancellationToken);

                var updateProduct = JsonSerializer.Serialize(new
                {
                    product.Id,
                    product.Name,
                    product.ProductId,
                    product.Quantity
                });
                await PublishMessageQueue("inventory.product", updateProduct);
            }
        }
    }
}