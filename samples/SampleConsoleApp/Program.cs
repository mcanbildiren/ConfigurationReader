using System;
using System.Threading;
using ConfigurationReader.Core.Exceptions;

namespace SampleConsoleApp
{
    public static class Program
    {
        private static void Main()
        {
            Console.WriteLine("Congifuration Reader - Örnek Konsol Uygulaması");

            var sqlHost = Environment.GetEnvironmentVariable("SQL_HOST") ?? "localhost";
            var redisHost = Environment.GetEnvironmentVariable("REDIS_HOST") ?? "localhost";
            var rabbitMqHost = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost";
            var rabbitMqUsername = Environment.GetEnvironmentVariable("RABBITMQ_USERNAME") ?? "admin";
            var rabbitMqPassword = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "admin123";
            
            var connectionString = $"Server={sqlHost},1433;Database=ConfigurationDB;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;";
            var redisConnectionString = $"{redisHost}:6379";
            const string applicationName = "SERVICE-A";

            Console.WriteLine($"Bağlanılıyor:");
            Console.WriteLine($"  SQL Server: {sqlHost}");
            Console.WriteLine($"  Redis: {redisHost}");
            Console.WriteLine($"  RabbitMQ: {rabbitMqHost}");
            Console.WriteLine($"  Uygulama: {applicationName}\n");

            try
            {
                using var configReader = new ConfigurationReader.Core.ConfigurationReader(
                    applicationName: applicationName,
                    connectionString: connectionString,
                    redisConnectionString: redisConnectionString,
                    rabbitMqHost: rabbitMqHost,
                    rabbitMqUsername: rabbitMqUsername,
                    rabbitMqPassword: rabbitMqPassword
                );

                Console.WriteLine("Başlangıç Configuration Değerleri:");
                Console.WriteLine("─────────────────────────────────");
                try
                {
                    var siteName = configReader.GetValue<string>("SiteName");
                    var maxConnections = configReader.GetValue<int>("MaxConnections");
                    var timeout = configReader.GetValue<double>("Timeout");
                    var isEnabled = configReader.GetValue<bool>("IsFeatureEnabled");
                    var apiKey = configReader.GetValue<string>("ApiKey");

                    Console.WriteLine($"  → SiteName: {siteName}");
                    Console.WriteLine($"  → MaxConnections: {maxConnections}");
                    Console.WriteLine($"  → Timeout: {timeout}");
                    Console.WriteLine($"  → IsFeatureEnabled: {isEnabled}");
                    Console.WriteLine($"  → ApiKey: {apiKey}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Değerler okunurken hata: {ex.Message}");
                }

                Console.WriteLine("\nRabbitMQ üzerinden configuration değişiklikleri dinleniyor...");
                Console.WriteLine("Anlık güncellemeleri görmek için Web Portal'da (http://localhost:5001) bir configuration değiştirin");

                while (true)
                {
                    Thread.Sleep(1000);
                }
            }
            catch (ConfigurationException ex)
            {
                
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Hata: {ex.InnerException.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n✗ Beklenmeyen hata: {ex.Message}");
            }
        }
    }
}

