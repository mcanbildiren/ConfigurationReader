using System;
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

namespace ConfigurationReader.Web.Services
{
    public class RabbitMqPublisher : IDisposable
    {
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private const string ExchangeName = "configuration.events";
        private const string QueueName = "configuration.changes";
        private const string RoutingKey = "configuration.changed";
        private bool _disposed;

        public RabbitMqPublisher(string host, string username, string password)
        {
            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = host,
                    UserName = username,
                    Password = password,
                    Port = 5672,
                    AutomaticRecoveryEnabled = true,
                    NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
                };

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();

                _channel.ExchangeDeclare(
                    exchange: ExchangeName,
                    type: ExchangeType.Topic,
                    durable: true,
                    autoDelete: false
                );

                _channel.QueueDeclare(
                    queue: QueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null
                );

                _channel.QueueBind(
                    queue: QueueName,
                    exchange: ExchangeName,
                    routingKey: RoutingKey
                );

                Console.WriteLine($"[RabbitMqPublisher] RabbitMQ'ya {host} adresinden bağlanıldı");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RabbitMqPublisher] RabbitMQ'ya bağlanılamadı: {ex.Message}");
                throw;
            }
        }

        public void PublishConfigurationChanged(string applicationName, string action)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(RabbitMqPublisher));

            try
            {
                var message = new
                {
                    ApplicationName = applicationName,
                    Action = action,
                    Timestamp = DateTime.UtcNow
                };

                var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

                var properties = _channel.CreateBasicProperties();
                properties.Persistent = true;
                properties.ContentType = "application/json";
                properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

                _channel.BasicPublish(
                    exchange: ExchangeName,
                    routingKey: RoutingKey,
                    basicProperties: properties,
                    body: body
                );

                Console.WriteLine($"[RabbitMqPublisher] Event yayınlandı: {applicationName} - {action}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RabbitMqPublisher] Event yayınlanamadı: {ex.Message}");
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            try
            {
                _channel?.Close();
                _channel?.Dispose();
                _connection?.Close();
                _connection?.Dispose();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RabbitMqPublisher] Temizleme sırasında hata: {ex.Message}");
            }

            _disposed = true;
        }
    }
}

