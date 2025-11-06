using System;

namespace ConfigurationReader.Core.Models
{
    public class ConfigurationItem
    {
        public int Id { get; set; }
        public string ApplicationName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}