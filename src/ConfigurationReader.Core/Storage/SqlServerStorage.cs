using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using ConfigurationReader.Core.Exceptions;
using ConfigurationReader.Core.Interfaces;
using ConfigurationReader.Core.Models;

namespace ConfigurationReader.Core.Storage
{
    public class SqlServerStorage : IConfigurationStorage
    {
        private readonly string _connectionString;

        public SqlServerStorage(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentNullException(nameof(connectionString));

            _connectionString = connectionString;
        }

        public async Task<List<ConfigurationItem>> GetAllAsync(string applicationName)
        {
            if (string.IsNullOrWhiteSpace(applicationName))
                throw new ArgumentNullException(nameof(applicationName));

            try
            {
                await using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                const string query = @"
                    SELECT 
                        Id, 
                        ApplicationName, 
                        Name, 
                        Value, 
                        Type, 
                        IsActive, 
                        CreatedAt, 
                        UpdatedAt
                    FROM ConfigurationItems
                    WHERE ApplicationName = @ApplicationName
                      AND IsActive = 1
                    ORDER BY Name";

                var items = await connection.QueryAsync<ConfigurationItem>(
                    query,
                    new { ApplicationName = applicationName }
                );

                return items.ToList();
            }
            catch (SqlException ex)
            {
                throw new ConfigurationException(
                    $"'{applicationName}' uygulaması için configuration'lar veritabanından alınamadı", 
                    ex
                );
            }
            catch (Exception ex)
            {
                throw new ConfigurationException(
                    $"'{applicationName}' uygulaması için configuration'lar alınırken beklenmeyen hata oluştu", 
                    ex
                );
            }
        }

        public async Task<List<ConfigurationItem>> GetChangedAfterAsync(string applicationName, DateTime after)
        {
            if (string.IsNullOrWhiteSpace(applicationName))
                throw new ArgumentNullException(nameof(applicationName));

            try
            {
                await using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                const string query = @"
                    SELECT 
                        Id, 
                        ApplicationName, 
                        Name, 
                        Value, 
                        Type, 
                        IsActive, 
                        CreatedAt, 
                        UpdatedAt
                    FROM ConfigurationItems
                    WHERE ApplicationName = @ApplicationName
                      AND IsActive = 1
                      AND UpdatedAt > @After
                    ORDER BY UpdatedAt DESC";

                var items = await connection.QueryAsync<ConfigurationItem>(
                    query,
                    new { ApplicationName = applicationName, After = after }
                );

                return items.ToList();
            }
            catch (SqlException ex)
            {
                throw new ConfigurationException(
                    $"'{applicationName}' uygulaması için değişen configuration'lar veritabanından alınamadı", 
                    ex
                );
            }
            catch (Exception ex)
            {
                throw new ConfigurationException(
                    $"'{applicationName}' uygulaması için değişen configuration'lar alınırken beklenmeyen hata oluştu", 
                    ex
                );
            }
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                await connection.ExecuteScalarAsync<int>("SELECT 1");
                
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}

