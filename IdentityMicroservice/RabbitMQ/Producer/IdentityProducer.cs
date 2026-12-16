using System.Text;
using System.Text.Json;
using RabbitMQ.AMQP.Client;
using RabbitMQ.AMQP.Client.Impl;

namespace IdentityMicroservice.RabbitMQ.Producer;

public class IdentityProducer : IProducer
{
    private readonly ILogger<IdentityProducer> _logger;
    private readonly IConnection _connection;

    public IdentityProducer(ILogger<IdentityProducer> logger, IConnection connection)
    {
        _logger = logger;
        _connection = connection;
    }
    
    public async Task PublishAsync<T>(T message, string exchange, string routingKey)
    {
        IPublisher publisher = await _connection
            .PublisherBuilder()
            .Exchange(exchange)
            .Key(routingKey)
            .BuildAsync();
        try
        {
            string json = JsonSerializer.Serialize(message);
            var amqpMessage = new AmqpMessage(Encoding.UTF8.GetBytes(json));
            await publisher.PublishAsync(amqpMessage);
            _logger.LogInformation($"Besked sendt til: {exchange}, med key: {routingKey}: {json}", exchange, json);
        
        }
        finally
        {
            await publisher.CloseAsync();
        }
    }
}