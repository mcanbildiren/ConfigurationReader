using System;
using System.Diagnostics;
using System.Threading.Tasks;
using ConfigurationReader.Core.Cache;
using ConfigurationReader.Core.Exceptions;
using ConfigurationReader.Core.Interfaces;
using ConfigurationReader.Core.Services;
using ConfigurationReader.Core.Storage;

namespace ConfigurationReader.Core
{
    public class ConfigurationReader : IDisposable
    {
        private readonly string _applicationName;
        private readonly string _callerAssemblyName;
        private readonly IConfigurationStorage _storage;
        private readonly IConfigurationCache _cache;
        private readonly ITypeConverter _typeConverter;
        private readonly RabbitMqConsumer _rabbitMqConsumer;
        private bool _disposed;
        private bool _initialized;
        
        public ConfigurationReader(
            string applicationName, 
            string connectionString, 
            string redisConnectionString,
            string rabbitMqHost,
            string rabbitMqUsername,
            string rabbitMqPassword)
        {
            if (string.IsNullOrWhiteSpace(applicationName))
                throw new ArgumentNullException(nameof(applicationName));

            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentNullException(nameof(connectionString));

            if (string.IsNullOrWhiteSpace(redisConnectionString))
                throw new ArgumentNullException(nameof(redisConnectionString), "Redis connection string gereklidir");

            if (string.IsNullOrWhiteSpace(rabbitMqHost))
                throw new ArgumentNullException(nameof(rabbitMqHost), "RabbitMQ host gereklidir");

            if (string.IsNullOrWhiteSpace(rabbitMqUsername))
                throw new ArgumentNullException(nameof(rabbitMqUsername), "RabbitMQ kullanıcı adı gereklidir");

            if (string.IsNullOrWhiteSpace(rabbitMqPassword))
                throw new ArgumentNullException(nameof(rabbitMqPassword), "RabbitMQ şifre gereklidir");

            _applicationName = applicationName;

            _callerAssemblyName = GetCallerAssemblyName();
            
            _storage = new SqlServerStorage(connectionString);

            try
            {
                _cache = new RedisCache(redisConnectionString, applicationName);
                Console.WriteLine($"[ConfigurationReader] '{applicationName}' için Redis cache kullanılıyor");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Redis önbelleği başlatılamadı. Bu configuration sistemi için Redis gereklidir. Hata: {ex.Message}", 
                    ex
                );
            }

            _typeConverter = new TypeConverter();

            try
            {
                _rabbitMqConsumer = new RabbitMqConsumer(
                    rabbitMqHost, 
                    rabbitMqUsername, 
                    rabbitMqPassword,
                    _storage,
                    _cache,
                    applicationName
                );

                _rabbitMqConsumer.ConfigurationChanged += OnConfigurationChanged;

                Console.WriteLine($"[ConfigurationReader] '{applicationName}' için event tabanlı güncellemeler kullanılıyor");
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"RabbitMQ consumer başlatılamadı. Bu configuration sistemi için RabbitMQ gereklidir. Hata: {ex.Message}", 
                    ex
                );
            }

            InitializeAsync().GetAwaiter().GetResult();
        }

        public T GetValue<T>(string key)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(ConfigurationReader));

            if (!_initialized)
                throw new InvalidOperationException("ConfigurationReader başlatılmadı");

            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentNullException(nameof(key));

            var callerInfo = GetCallerInfo();
            Console.WriteLine($"[GetValue] Çağıran: {callerInfo} | Anahtar: '{key}' | Tip: {typeof(T).Name}");

            var value = _cache.GetValue(key);
            if (value == null)
            {
                throw new ConfigurationException(
                    key,
                    typeof(T).Name,
                    $"'{_applicationName}' uygulaması için configuration anahtarı '{key}' bulunamadı"
                );
            }

            var typeName = _cache.GetType(key);
            if (string.IsNullOrWhiteSpace(typeName))
            {
                throw new ConfigurationException(
                    key,
                    typeof(T).Name,
                    $"'{key}' anahtarı için configuration tipi bulunamadı"
                );
            }

            try
            {
                return _typeConverter.Convert<T>(value, typeName);
            }
            catch (ConfigurationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new ConfigurationException(
                    key,
                    typeof(T).Name,
                    $"Configuration anahtarı '{key}' '{typeof(T).Name}' tipine dönüştürülemedi",
                    ex
                );
            }
        }

        private async Task InitializeAsync()
        {
            const int maxRetries = 3;
            const int retryDelayMs = 1000;

            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    var isConnected = await _storage.TestConnectionAsync();
                    if (!isConnected)
                    {
                        if (attempt == maxRetries)
                        {
                            throw new ConfigurationException(
                                "Birden fazla denemeden sonra configuration depolamaya bağlanılamadı. Lütfen connection string ve veritabanı erişilebilirliğini kontrol edin."
                            );
                        }
                        
                        await Task.Delay(retryDelayMs * attempt);
                        continue;
                    }

                    var configurations = await _storage.GetAllAsync(_applicationName);
                    
                    if (configurations == null || configurations.Count == 0)
                    {
                        throw new ConfigurationException(
                            $"'{_applicationName}' uygulaması için aktif configuration bulunamadı. Lütfen veritabanına configuration ekleyin."
                        );
                    }

                    _cache.UpdateCache(configurations);

                    _rabbitMqConsumer.StartConsuming();

                    _initialized = true;
                    return;
                }
                catch (ConfigurationException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    if (attempt == maxRetries)
                    {
                        throw new ConfigurationException(
                            "Birden fazla denemeden sonra ConfigurationReader başlatılamadı",
                            ex
                        );
                    }
                    
                    await Task.Delay(retryDelayMs * attempt);
                }
            }
        }

        private void OnConfigurationChanged(object? sender, ConfigurationChangedEventArgs e)
        {
            Console.WriteLine($"\n[ConfigurationReader] '{e.ApplicationName}' için configuration değişti: {e.Action} - {e.Timestamp:HH:mm:ss}");
            Console.WriteLine("[ConfigurationReader] Redis cache veritabanından en son değerlerle güncellendi");

            try
            {
                Console.WriteLine("Redis'ten güncellenen değerler:");
                if (_cache.HasKey("SiteName"))
                {
                    var siteName = GetValue<string>("SiteName");
                    Console.WriteLine($"   → SiteName: {siteName}");
                }
                if (_cache.HasKey("MaxConnections"))
                {
                    var maxConn = GetValue<int>("MaxConnections");
                    Console.WriteLine($"   → MaxConnections: {maxConn}");
                }
                if (_cache.HasKey("IsFeatureEnabled"))
                {
                    var isEnabled = GetValue<bool>("IsFeatureEnabled");
                    Console.WriteLine($"   → IsFeatureEnabled: {isEnabled}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"   (Bazı değerler okunamadı: {ex.Message})");
            }
            Console.WriteLine();
        }

        private string GetCallerAssemblyName()
        {
            try
            {
                var stackTrace = new StackTrace();

                for (int i = 2; i < stackTrace.FrameCount; i++)
                {
                    var frame = stackTrace.GetFrame(i);
                    var method = frame?.GetMethod();
                    
                    if (method != null)
                    {
                        var declaringType = method.DeclaringType;
                        if (declaringType != null)
                        {
                            var assemblyName = declaringType.Assembly.GetName().Name;

                            if (!string.IsNullOrEmpty(assemblyName) &&
                                !assemblyName.StartsWith("System.") && 
                                !assemblyName.StartsWith("Microsoft.") &&
                                assemblyName != "ConfigurationReader.Core")
                            {
                                return assemblyName;
                            }
                        }
                    }
                }
                
                return string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private string GetCallerInfo()
        {
            try
            {
                var stackTrace = new StackTrace();
                bool foundConfigReaderCore = false;
                bool foundRabbitMq = false;

                for (int i = 2; i < stackTrace.FrameCount; i++)
                {
                    var frame = stackTrace.GetFrame(i);
                    var method = frame?.GetMethod();
                    
                    if (method != null)
                    {
                        var declaringType = method.DeclaringType;
                        if (declaringType != null)
                        {
                            var assemblyName = declaringType.Assembly.GetName().Name;
                            var className = declaringType.Name;
                            var methodName = method.Name;

                            if (assemblyName == "ConfigurationReader.Core")
                            {
                                foundConfigReaderCore = true;
                                continue;
                            }
                            
                            if (!string.IsNullOrEmpty(assemblyName) && assemblyName.StartsWith("RabbitMQ."))
                            {
                                foundRabbitMq = true;
                                continue;
                            }

                            if (!string.IsNullOrEmpty(assemblyName) &&
                                !assemblyName.StartsWith("System.") && 
                                !assemblyName.StartsWith("Microsoft."))
                            {
                                return $"{assemblyName}::{className}.{methodName}()";
                            }
                        }
                    }
                }

                if (foundConfigReaderCore || foundRabbitMq)
                {
                    if (!string.IsNullOrEmpty(_callerAssemblyName))
                    {
                        return $"{_callerAssemblyName} (Event-Driven)";
                    }
                    return $"{_applicationName} (Event-Driven)";
                }
                
                return "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _rabbitMqConsumer?.Dispose();
            (_cache as IDisposable)?.Dispose();
            _disposed = true;
        }
    }
}