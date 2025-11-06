using System;
using System.Globalization;
using ConfigurationReader.Core.Exceptions;
using ConfigurationReader.Core.Interfaces;

namespace ConfigurationReader.Core.Services
{
    public class TypeConverter : ITypeConverter
    {
        public T Convert<T>(string value, string typeName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ConfigurationException($"'{typeName}' tipi için configuration değeri null veya boş");
            }

            try
            {
                var targetType = typeof(T);

                if (targetType == typeof(string))
                {
                    return (T)(object)value;
                }

                if (targetType == typeof(int))
                {
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intResult))
                    {
                        return (T)(object)intResult;
                    }
                    throw new ConfigurationException($"'{value}' değeri int'e dönüştürülemez");
                }

                if (targetType == typeof(double))
                {
                    if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double doubleResult))
                    {
                        return (T)(object)doubleResult;
                    }
                    throw new ConfigurationException($"'{value}' değeri double'a dönüştürülemez");
                }

                if (targetType == typeof(bool))
                {
                    var normalizedValue = value.Trim().ToLowerInvariant();

                    if (normalizedValue == "true" || normalizedValue == "1" || normalizedValue == "yes")
                    {
                        return (T)(object)true;
                    }

                    if (normalizedValue == "false" || normalizedValue == "0" || normalizedValue == "no")
                    {
                        return (T)(object)false;
                    }
                    
                    throw new ConfigurationException($"'{value}' değeri boolean'a dönüştürülemez. Geçerli değerler: true/false, 1/0, yes/no");
                }

                throw new ConfigurationException($"'{targetType.Name}' tipi desteklenmiyor. Desteklenen tipler: string, int, double, boolean");
            }
            catch (ConfigurationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new ConfigurationException($"'{value}' değeri '{typeof(T).Name}' tipine dönüştürülürken hata oluştu", ex);
            }
        }
    }
}

