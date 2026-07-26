using RabbitMQ.Client;

namespace EDA_Customer.RabbitMq;

public class RabbitMqService : BackgroundService
{
    private readonly IRabbitMqUtil _rabbitMqUtil;
    private IChannel _channel;
    private IConnection _connection;

    public RabbitMqService(IRabbitMqUtil rabbitMqUtil)
    {
        _rabbitMqUtil = rabbitMqUtil;
    }
    
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        
        var factory = new ConnectionFactory()
        {
            HostName = "localhost",
            UserName = "guest",
            Password = "guest",
        };
        
        _connection = await factory.CreateConnectionAsync();
        _channel = await _connection.CreateChannelAsync();
        
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _rabbitMqUtil.ListenMessageQueue(_channel, "inventory.product", stoppingToken);
    }
    
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel != null) await _channel.CloseAsync();
        if (_connection != null) await _connection.CloseAsync();
        
        await base.StopAsync(cancellationToken);
    }
}