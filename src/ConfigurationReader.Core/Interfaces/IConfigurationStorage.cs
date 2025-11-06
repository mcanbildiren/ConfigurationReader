using System.Collections.Generic;
using System.Threading.Tasks;
using ConfigurationReader.Core.Models;

namespace ConfigurationReader.Core.Interfaces
{
    public interface IConfigurationStorage
    {
        Task<List<ConfigurationItem>> GetAllAsync(string applicationName);
        Task<bool> TestConnectionAsync();
    }
}