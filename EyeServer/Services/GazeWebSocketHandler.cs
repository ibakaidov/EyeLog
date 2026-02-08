using System.Net.WebSockets;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace EyeServer.Services
{
    public sealed class GazeWebSocketHandler
    {
        private readonly GazeBroadcaster _broadcaster;
        private readonly SessionRegistry _sessionRegistry;

        public GazeWebSocketHandler(GazeBroadcaster broadcaster, SessionRegistry sessionRegistry)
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

        private static bool TryGetSessionId(HttpContext context, out System.Guid sessionId)
        {
            sessionId = System.Guid.Empty;
            if (!context.Request.Headers.TryGetValue(SessionHeaders.SessionHeader, out var raw))
            {
                return false;
            }

            return System.Guid.TryParse(raw, out sessionId);
        }
    }
}
