using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EDA_Customer.Data;
using EDA_Customer.Interface;
using EDA_Customer.Model;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;


namespace EDA_Customer.RabbitMq;

public class RabbitMqUtil : IRabbitMqUtil
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<RabbitMqUtil> _logger;

    public RabbitMqUtil(IServiceScopeFactory serviceScopeFactory, ILogger<RabbitMqUtil>  logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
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
            
            try
            {
                await ParseInventoryProductMessage(body, ea, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process message on {RoutingKey}: {Message}", ea.RoutingKey, body);
            }
        };

        channel.BasicConsumeAsync(queue: "inventory.product", autoAck: true, consumer: consumererism);

        await Task.CompletedTask;
    }
    
    
    private async Task ParseInventoryProductMessage(string message, BasicDeliverEventArgs ea, CancellationToken cancellationToken)
    {
        var type = ea.RoutingKey;
        if (type != "inventory.product")
        {
            return;
        }

        using var scope = _serviceScopeFactory.CreateScope();
        var productRepository = scope.ServiceProvider.GetRequiredService<IProductRepository>();

        JsonNode? data;
        try
        {
            data = JsonNode.Parse(message);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse inventory.product message payload: {Message}", message);
            return;
        }

        var productIdRaw = data?["ProductId"]?.GetValue<string>();
        if (!Guid.TryParse(productIdRaw, out var productGuid))
        {
            _logger.LogWarning("inventory.product message missing or invalid ProductId. Payload: {Message}", message);
            return;
        }

        var name = data?["Name"]?.GetValue<string>() ?? string.Empty;
        var quantity = data?["Quantity"]?.GetValue<int>() ?? 0;

        var success = await productRepository.UpsertProductAsync(productGuid, name, quantity, cancellationToken);
        
        if (!success)
        {
            _logger.LogError("Failed to upsert product {ProductId} from inventory.product message.", productGuid);
        }
    }

    
    
}