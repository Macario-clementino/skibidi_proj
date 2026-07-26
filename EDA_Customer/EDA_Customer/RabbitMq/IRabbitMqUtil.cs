using RabbitMQ.Client;

namespace EDA_Customer.RabbitMq;

public interface IRabbitMqUtil
{
    Task PublishMessageQueue(string routingKey, string eventData);

    Task ListenMessageQueue(IChannel channel, string routingKey, CancellationToken cancellationToken);
}