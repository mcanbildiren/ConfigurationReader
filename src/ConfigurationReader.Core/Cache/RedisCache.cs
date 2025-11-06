using System;
using System.Collections.Generic;
using System.Linq;
using ConfigurationReader.Core.Interfaces;
using ConfigurationReader.Core.Models;
using StackExchange.Redis;

namespace ConfigurationReader.Core.Cache
{
    public class RedisCache : IConfigurationCache, IDisposable
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly IDatabase _db;
        private readonly string _keyPrefix;
        private DateTime _lastRefreshTime;
        private bool _disposed;

        public RedisCache(string redisConnectionString, string applicationName)
        {
            if (string.IsNullOrWhiteSpace(redisConnectionString))
                throw new ArgumentNullException(nameof(redisConnectionString));

            if (string.IsNullOrWhiteSpace(applicationName))
                throw new ArgumentNullException(nameof(applicationName));

            try
            {
                _redis = ConnectionMultiplexer.Connect(redisConnectionString);
                _db = _redis.GetDatabase();
                _keyPrefix = $"config:{applicationName}";
                _lastRefreshTime = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Redis bağlantı hatası: '{redisConnectionString}'.", 
                    ex
                );
            }
        }

        public string? GetValue(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return null;

            try
            {
                var redisKey = $"{_keyPrefix}:values";
                return _db.HashGet(redisKey, key.ToLowerInvariant());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RedisCache] '{key}' anahtarı için değer alınırken hata: {ex.Message}");
                return null;
            }
        }

        public string? GetType(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return null;

            try
            {
                var redisKey = $"{_keyPrefix}:types";
                return _db.HashGet(redisKey, key.ToLowerInvariant());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RedisCache] '{key}' anahtarı için tip alınırken hata: {ex.Message}");
                return null;
            }
        }

        public bool HasKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return false;

            try
            {
                var redisKey = $"{_keyPrefix}:values";
                return _db.HashExists(redisKey, key.ToLowerInvariant());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RedisCache] '{key}' anahtarının varlığı kontrol edilirken hata: {ex.Message}");
                return false;
            }
        }

        public void UpdateCache(List<ConfigurationItem> items)
        {
            if (items == null)
                throw new ArgumentNullException(nameof(items));

            try
            {
                var valuesKey = $"{_keyPrefix}:values";
                var typesKey = $"{_keyPrefix}:types";

                var transaction = _db.CreateTransaction();

                transaction.KeyDeleteAsync(valuesKey);
                transaction.KeyDeleteAsync(typesKey);

                var valueEntries = items
                    .Where(i => i.IsActive && !string.IsNullOrWhiteSpace(i.Name))
                    .Select(i => new HashEntry(i.Name.ToLowerInvariant(), i.Value))
                    .ToArray();

                var typeEntries = items
                    .Where(i => i.IsActive && !string.IsNullOrWhiteSpace(i.Name))
                    .Select(i => new HashEntry(i.Name.ToLowerInvariant(), i.Type))
                    .ToArray();

                if (valueEntries.Any())
                {
                    transaction.HashSetAsync(valuesKey, valueEntries);
                    transaction.HashSetAsync(typesKey, typeEntries);
                }

                var success = transaction.Execute();

                if (success)
                {
                    _lastRefreshTime = DateTime.UtcNow;
                    Console.WriteLine($"[RedisCache] Önbellek {valueEntries.Length} configuration ile güncellendi");
                }
                else
                {
                    Console.WriteLine($"[RedisCache] Önbellek güncellenemedi");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RedisCache] Önbellek güncellenirken hata: {ex.Message}");
                throw;
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            try
            {
                _redis.Dispose();
            }
            catch
            {
            }

            _disposed = true;
        }
    }
}