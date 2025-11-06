using System;
using System.Threading;
using System.Threading.Tasks;
using ConfigurationReader.Core.Interfaces;

namespace ConfigurationReader.Core.Services
{
    public class RefreshService : IDisposable
    {
        private readonly IConfigurationStorage _storage;
        private readonly IConfigurationCache _cache;
        private readonly string _applicationName;
        private readonly int _refreshInterval;
        private Timer? _timer;
        private int _isRefreshing;
        private bool _disposed;

        public event EventHandler<RefreshEventArgs>? RefreshCompleted;
        public event EventHandler<RefreshErrorEventArgs>? RefreshError;

        public RefreshService(
            IConfigurationStorage storage,
            IConfigurationCache cache,
            string applicationName,
            int refreshIntervalInMs)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
            _applicationName = applicationName ?? throw new ArgumentNullException(nameof(applicationName));
            
            if (refreshIntervalInMs <= 0)
                throw new ArgumentException("Refresh interval must be greater than 0", nameof(refreshIntervalInMs));
            
            _refreshInterval = refreshIntervalInMs;
        }

        public void Start()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(RefreshService));

            _timer = new Timer(
                callback: async _ => await RefreshCallbackAsync(),
                state: null,
                dueTime: _refreshInterval,
                period: _refreshInterval
            );
        }

        public void Stop()
        {
            _timer?.Change(Timeout.Infinite, Timeout.Infinite);
        }

        private async Task RefreshCallbackAsync()
        {
            if (Interlocked.CompareExchange(ref _isRefreshing, 1, 0) == 1)
            {
                return;
            }

            try
            {
                var isConnected = await _storage.TestConnectionAsync();
                if (!isConnected)
                {
                    OnRefreshError(new RefreshErrorEventArgs(
                        _applicationName,
                        new Exception("Cannot connect to storage. Using cached configuration.")
                    ));
                    return;
                }

                var configurations = await _storage.GetAllAsync(_applicationName);

                _cache.UpdateCache(configurations);

                OnRefreshCompleted(new RefreshEventArgs(
                    _applicationName,
                    configurations.Count,
                    DateTime.UtcNow
                ));
            }
            catch (Exception ex)
            {
                OnRefreshError(new RefreshErrorEventArgs(_applicationName, ex));
            }
            finally
            {
                Interlocked.Exchange(ref _isRefreshing, 0);
            }
        }

        protected virtual void OnRefreshCompleted(RefreshEventArgs e)
        {
            RefreshCompleted?.Invoke(this, e);
        }

        protected virtual void OnRefreshError(RefreshErrorEventArgs e)
        {
            RefreshError?.Invoke(this, e);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            Stop();
            _timer?.Dispose();
            _disposed = true;
        }
    }

    public class RefreshEventArgs : EventArgs
    {
        public string ApplicationName { get; }
        public int ConfigurationCount { get; }
        public DateTime RefreshTime { get; }

        public RefreshEventArgs(string applicationName, int configurationCount, DateTime refreshTime)
        {
            ApplicationName = applicationName;
            ConfigurationCount = configurationCount;
            RefreshTime = refreshTime;
        }
    }

    public class RefreshErrorEventArgs : EventArgs
    {
        public string ApplicationName { get; }
        public Exception Exception { get; }

        public RefreshErrorEventArgs(string applicationName, Exception exception)
        {
            ApplicationName = applicationName;
            Exception = exception;
        }
    }
}

