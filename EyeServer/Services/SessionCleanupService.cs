using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;

namespace EyeServer.Services
{
    public sealed class SessionCleanupService : IHostedService, IDisposable
    {
        private readonly SessionRegistry _registry;
        private readonly TrackBroadcaster _trackBroadcaster;
        private readonly GazeBroadcaster _gazeBroadcaster;
        private readonly SessionOptions _options;
        private Timer _timer;
        private int _isRunning;

        public SessionCleanupService(
            SessionRegistry registry,
            TrackBroadcaster trackBroadcaster,
            GazeBroadcaster gazeBroadcaster,
            SessionOptions options)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _trackBroadcaster = trackBroadcaster ?? throw new ArgumentNullException(nameof(trackBroadcaster));
            _gazeBroadcaster = gazeBroadcaster ?? throw new ArgumentNullException(nameof(gazeBroadcaster));
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _timer = new Timer(OnTimer, null, _options.CleanupInterval, _options.CleanupInterval);
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _timer?.Change(Timeout.Infinite, Timeout.Infinite);
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }

        private void OnTimer(object state)
        {
            if (Interlocked.Exchange(ref _isRunning, 1) == 1)
            {
                return;
            }

            try
            {
                var expired = _registry.ExpireStale();
                foreach (var sessionId in expired)
                {
                    _ = _trackBroadcaster.RemoveSessionAsync(sessionId);
                    _ = _gazeBroadcaster.RemoveSessionAsync(sessionId);
                }
            }
            finally
            {
                Interlocked.Exchange(ref _isRunning, 0);
            }
        }
    }
}
