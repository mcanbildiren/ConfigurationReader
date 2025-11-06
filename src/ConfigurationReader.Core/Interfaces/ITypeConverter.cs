namespace ConfigurationReader.Core.Interfaces
{
    public interface ITypeConverter
    {
        T Convert<T>(string value, string typeName);
    }
}