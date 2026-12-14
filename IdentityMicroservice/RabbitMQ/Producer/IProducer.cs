namespace IdentityMicroservice.RabbitMQ.Producer;

public interface IProducer
{
    Task PublishAsync<T>(T message, string exchange, string routingKey);
}