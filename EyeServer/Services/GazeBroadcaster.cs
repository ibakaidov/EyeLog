using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EyeServer.Models;
using Newtonsoft.Json;

namespace EyeServer.Services
{
    public sealed class GazeBroadcaster
    {
        private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<WebSocket, byte>> _sockets =
            new ConcurrentDictionary<Guid, ConcurrentDictionary<WebSocket, byte>>();

        public void Add(Guid sessionId, WebSocket socket)
        {
            var group = _sockets.GetOrAdd(sessionId, _ => new ConcurrentDictionary<WebSocket, byte>());
            group.TryAdd(socket, 0);
        }

        public void Remove(Guid sessionId, WebSocket socket)
        {
            if (!_sockets.TryGetValue(sessionId, out var group))
            {
                return;
            }

            group.TryRemove(socket, out _);
            if (group.IsEmpty)
            {
                _sockets.TryRemove(sessionId, out _);
            }
        }

        public async Task BroadcastAsync(GazePointDto gaze, CancellationToken cancellationToken)
        {
            var payload = JsonConvert.SerializeObject(gaze);
            var buffer = Encoding.UTF8.GetBytes(payload);
            var segment = new ArraySegment<byte>(buffer);

            foreach (var group in _sockets)
            {
                foreach (var socket in group.Value.Keys)
                {
                    if (socket.State != WebSocketState.Open)
                    {
                        Remove(group.Key, socket);
                        continue;
                    }

                    try
                    {
                        await socket.SendAsync(segment, WebSocketMessageType.Text, true, cancellationToken);
                    }
                    catch
                    {
                        Remove(group.Key, socket);
                    }
                }
            }
        }

        public async Task RemoveSessionAsync(Guid sessionId)
        {
            if (!_sockets.TryRemove(sessionId, out var group))
            {
                return;
            }

            var tasks = new List<Task>();
            foreach (var socket in group.Keys)
            {
                if (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseReceived)
                {
                    tasks.Add(TryCloseAsync(socket));
                }
            }

            if (tasks.Count > 0)
            {
                try
                {
                    await Task.WhenAll(tasks);
                }
                catch
                {
                    // ignore close errors
                }
            }
        }

        private static async Task TryCloseAsync(WebSocket socket)
        {
            try
            {
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Session closed", CancellationToken.None);
            }
            catch
            {
                // ignore
            }
        }
    }
}
