using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using ConfigurationReader.Core.Interfaces;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ConfigurationReader.Core.Services
{
    public sealed class RabbitMqConsumer : IDisposable
    {
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly IConfigurationStorage _storage;
        private readonly IConfigurationCache _cache;
        private readonly string _applicationName;
        private const string ExchangeName = "configuration.events";
        private const string QueueName = "configuration.changes";
        private const string RoutingKey = "configuration.changed";
        private bool _disposed;
        private EventingBasicConsumer? _consumer;

        public event EventHandler<ConfigurationChangedEventArgs>? ConfigurationChanged;

        public RabbitMqConsumer(
            string host,
            string username,
            string password,
            IConfigurationStorage storage,
            IConfigurationCache cache,
            string applicationName)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
            _applicationName = applicationName ?? throw new ArgumentNullException(nameof(applicationName));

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

                _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

                Console.WriteLine($"[RabbitMqConsumer] '{_applicationName}' uygulaması için RabbitMQ'ya {host} adresinden bağlanıldı");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RabbitMqConsumer] RabbitMQ'ya bağlanılamadı: {ex.Message}");
                throw;
            }
        }

        public void StartConsuming()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(RabbitMqConsumer));

            _consumer = new EventingBasicConsumer(_channel);

            _consumer.Received += (sender, args) =>
            {
                try
                {
                    var body = args.Body.ToArray();
                    var messageJson = Encoding.UTF8.GetString(body);
                    var message = JsonSerializer.Deserialize<ConfigurationChangeMessage>(messageJson);

                    if (message != null && message.ApplicationName == _applicationName)
                    {
                        Console.WriteLine($"[RabbitMqConsumer] '{message.ApplicationName}' için değişiklik bildirimi alındı: {message.Action}");

                        RefreshCacheAsync().GetAwaiter().GetResult();

                        OnConfigurationChanged(new ConfigurationChangedEventArgs(
                            message.ApplicationName,
                            message.Action,
                            message.Timestamp
                        ));
                    }

                    _channel.BasicAck(deliveryTag: args.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[RabbitMqConsumer] Event işlenirken hata: {ex.Message}");
                    _channel.BasicNack(deliveryTag: args.DeliveryTag, multiple: false, requeue: true);
                }
            };

            _channel.BasicConsume(
                queue: QueueName,
                autoAck: false,
                consumer: _consumer
            );

            Console.WriteLine($"[RabbitMqConsumer] '{_applicationName}' için event dinleme başlatıldı");
        }

        private async Task RefreshCacheAsync()
        {
            try
            {
                var isConnected = await _storage.TestConnectionAsync();
                if (!isConnected)
                {
                    Console.WriteLine($"[RabbitMqConsumer] '{_applicationName}' için bağlanılamadı. Cache güncellenmedi.");
                    return;
                }

                var configurations = await _storage.GetAllAsync(_applicationName);

                _cache.UpdateCache(configurations);

                Console.WriteLine($"[RabbitMqConsumer] '{_applicationName}' için cache yenilendi: {configurations.Count} configuration yüklendi");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RabbitMqConsumer] '{_applicationName}' için cache yenilenirken hata: {ex.Message}");
            }
        }

        private void OnConfigurationChanged(ConfigurationChangedEventArgs e)
        {
            ConfigurationChanged?.Invoke(this, e);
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
                Console.WriteLine($"[RabbitMqConsumer] Temizleme sırasında hata: {ex.Message}");
            }

            _disposed = true;
        }
    }

    public class ConfigurationChangeMessage
    {
        public string ApplicationName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    public class ConfigurationChangedEventArgs : EventArgs
    {
        public string ApplicationName { get; }
        public string Action { get; }
        public DateTime Timestamp { get; }

        public ConfigurationChangedEventArgs(string applicationName, string action, DateTime timestamp)
        {
            ApplicationName = applicationName;
            Action = action;
            Timestamp = timestamp;
        }
    }
}

