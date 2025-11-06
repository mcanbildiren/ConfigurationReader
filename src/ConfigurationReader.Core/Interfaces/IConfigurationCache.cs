using System.Collections.Generic;
using ConfigurationReader.Core.Models;

namespace ConfigurationReader.Core.Interfaces
{
    public interface IConfigurationCache
    {
        string? GetValue(string key);
        string? GetType(string key);
        bool HasKey(string key);
        void UpdateCache(List<ConfigurationItem> items);
    }
}

