using RabbitMQ.Client;

namespace EDA_Inventory.RabbitMq;

public interface IRabbitMqUtil
{
    Task PublishMessageQueue(string routingKey, string eventData);
    Task ListenMessageQueue(IChannel? channel, string inventoryProduct, CancellationToken stoppingToken);
}