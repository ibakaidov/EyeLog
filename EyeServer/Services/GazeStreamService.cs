using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EyeServer.Models;
using Microsoft.Extensions.Hosting;
using Tobii.Interaction;

namespace EyeServer.Services
{
    public sealed class GazeStreamService : IHostedService
    {
        private readonly GazeBroadcaster _gazeBroadcaster;
        private readonly TrackBroadcaster _trackBroadcaster;
        private readonly SessionRegistry _sessionRegistry;
        private Host _host;

        public GazeStreamService(
            GazeBroadcaster gazeBroadcaster,
            TrackBroadcaster trackBroadcaster,
            SessionRegistry sessionRegistry)
        {
            _gazeBroadcaster = gazeBroadcaster;
            _trackBroadcaster = trackBroadcaster;
            _sessionRegistry = sessionRegistry;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            try
            {
                _host = new Host();
                _host.EnableConnection();
                _host.Streams.CreateGazePointDataStream().Next += OnGaze;
            }
            catch
            {
                // Keep the server running even if Tobii isn't available.
            }

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            try
            {
                if (_host != null)
                {
                    _host.DisableConnection();
                    _host.Dispose();
                }
            }
            catch
            {
                // ignore shutdown errors
            }

            return Task.CompletedTask;
        }

        private void OnGaze(object sender, StreamData<GazePointData> e)
        {
            var gaze = new GazePointDto
            {
                X = e.Data.X,
                Y = e.Data.Y,
                Timestamp = (long)e.Data.Timestamp
            };

            _ = _gazeBroadcaster.BroadcastAsync(gaze, CancellationToken.None);

            var updates = _sessionRegistry.ProcessGaze(gaze).ToList();
            foreach (var update in updates)
            {
                _ = _trackBroadcaster.BroadcastAsync(update, CancellationToken.None);
            }
        }
    }
}
