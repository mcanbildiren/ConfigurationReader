using System;

namespace ConfigurationReader.Core.Exceptions
{
    public class ConfigurationException : Exception
    {
        public string? Key { get; }
        public string? RequestedType { get; }

        public ConfigurationException(string message) : base(message)
        {
        }

        public ConfigurationException(string message, Exception innerException) 
            : base(message, innerException)
        {
        }

        public ConfigurationException(string key, string requestedType, string message) 
            : base(message)
        {
            Key = key;
            RequestedType = requestedType;
        }

        public ConfigurationException(string key, string requestedType, string message, Exception innerException) 
            : base(message, innerException)
        {
            Key = key;
            RequestedType = requestedType;
        }
    }
}

