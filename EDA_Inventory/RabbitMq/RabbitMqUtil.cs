using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EDA_Inventory.Data;
using EDA_Inventory.Interface;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace EDA_Inventory.RabbitMq;

public class RabbitMqUtil : IRabbitMqUtil
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<RabbitMqUtil> _logger;

    public RabbitMqUtil(IServiceScopeFactory serviceScopeFactory, ILogger<RabbitMqUtil> logger)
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
    

    public async Task ListenMessageQueue(IChannel? channel, string routingKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (channel == null)
        {
            _logger.LogError("Cannot listen on queue {RoutingKey}: channel is null.", routingKey);
            return;
        }
        
        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            
            _logger.LogInformation("Received message {RoutingKey}: {Message}", ea.RoutingKey, message);

            try
            {
                await ParseCustomerMessageFromTopic(message, ea, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process message on {RoutingKey}: {Message}", ea.RoutingKey, message);
            }
        };
        channel.BasicConsumeAsync(routingKey,true,consumer);
        
        await Task.CompletedTask;
    }

    private async Task ParseCustomerMessageFromTopic(string message, BasicDeliverEventArgs ea, CancellationToken cancellationToken)
    {
        var type = ea.RoutingKey;
        if (type != "inventory.customer")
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
        catch(JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse inventory.customer message payload: {Message}",  message);
            return;
        }
        
        var productIdRaw = data["ProductId"]?.GetValue<string>();
        if (!Guid.TryParse(productIdRaw, out var productGuid))
        {
            _logger.LogError("inventory.customer message missing or invalid productId: {Message}", message);
            return;
        }
        
        var product = await productRepository.GetProductByProductIdAsync(productGuid, cancellationToken);
        
        if (product == null)
        {
            _logger.LogWarning("Received purchase event for unknown ProductId {ProductId}. Payload: {Message}", productGuid, message);
            return;
        }

        var itemsBought = data?["TotalBought"]?.GetValue<int>() ?? 0;
        var currInHand = product.Quantity;

        if (itemsBought <= 0)
        {
            _logger.LogWarning("Received non-positive TotalBought ({ItemsBought}) for ProductId {ProductId}. Ignoring.", itemsBought, productGuid);
            return;
        }

        if (itemsBought <= currInHand)
        {
            product.Quantity = currInHand - itemsBought;
            await productRepository.SaveChangesAsync(cancellationToken);

            var updateProduct = JsonSerializer.Serialize(new
            {
                product.Id,
                product.Name,
                product.ProductId,
                product.Quantity
            });
            await PublishMessageQueue("inventory.product", updateProduct);
        }
        else
        {
            _logger.LogWarning(
                "Purchase of {ItemsBought} for ProductId {ProductId} exceeds available stock {CurrInHand}. Rejected.",
                itemsBought, productGuid, currInHand);
        }

    }
}