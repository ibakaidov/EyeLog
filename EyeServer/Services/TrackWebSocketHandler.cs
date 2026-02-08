using System;
using System.Net.WebSockets;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace EyeServer.Services
{
    public sealed class TrackWebSocketHandler
    {
        private readonly TrackBroadcaster _broadcaster;
        private readonly SessionRegistry _sessionRegistry;

        public TrackWebSocketHandler(TrackBroadcaster broadcaster, SessionRegistry sessionRegistry)
        {
            _broadcaster = broadcaster;
            _sessionRegistry = sessionRegistry;
        }

        public async Task HandleAsync(HttpContext context)
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = 400;
                return;
            }

            if (!TryGetSessionId(context, out var sessionId))
            {
                context.Response.StatusCode = 400;
                return;
            }

            if (!_sessionRegistry.IsActive(sessionId))
            {
                context.Response.StatusCode = 404;
                return;
            }

            using (var socket = await context.WebSockets.AcceptWebSocketAsync())
            {
                _broadcaster.Add(sessionId, socket);
                await WebSocketHelpers.ReceiveUntilClosedAsync(socket, context.RequestAborted);
                _broadcaster.Remove(sessionId, socket);
            }
        }

        private static bool TryGetSessionId(HttpContext context, out Guid sessionId)
        {
            sessionId = Guid.Empty;
            if (!context.Request.Headers.TryGetValue(SessionHeaders.SessionHeader, out var raw))
            {
                return false;
            }

            return Guid.TryParse(raw, out sessionId);
        }
    }
}
