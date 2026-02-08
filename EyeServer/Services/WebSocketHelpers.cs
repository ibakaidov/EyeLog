using System;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace EyeServer.Services
{
    public static class WebSocketHelpers
    {
        public static async Task ReceiveUntilClosedAsync(WebSocket socket, CancellationToken cancellationToken)
        {
            var buffer = new byte[1024];
            while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                WebSocketReceiveResult result;
                try
                {
                    result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                }
                catch
                {
                    break;
                }

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    try
                    {
                        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
                    }
                    catch
                    {
                        // ignore
                    }
                    break;
                }
            }
        }
    }
}
