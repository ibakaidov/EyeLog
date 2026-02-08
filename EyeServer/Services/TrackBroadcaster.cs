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
    public sealed class TrackBroadcaster
    {
        private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<WebSocket, byte>> _sockets =
            new ConcurrentDictionary<Guid, ConcurrentDictionary<WebSocket, byte>>();

        public void Add(Guid uuid, WebSocket socket)
        {
            var group = _sockets.GetOrAdd(uuid, _ => new ConcurrentDictionary<WebSocket, byte>());
            group.TryAdd(socket, 0);
        }

        public void Remove(Guid uuid, WebSocket socket)
        {
            if (!_sockets.TryGetValue(uuid, out var group))
            {
                return;
            }

            group.TryRemove(socket, out _);
            if (group.IsEmpty)
            {
                _sockets.TryRemove(uuid, out _);
            }
        }

        public async Task BroadcastAsync(TrackUpdateDto update, CancellationToken cancellationToken)
        {
            if (!_sockets.TryGetValue(update.Uuid, out var group))
            {
                return;
            }

            var payload = JsonConvert.SerializeObject(update);
            var buffer = Encoding.UTF8.GetBytes(payload);
            var segment = new ArraySegment<byte>(buffer);

            foreach (var socket in group.Keys)
            {
                if (socket.State != WebSocketState.Open)
                {
                    Remove(update.Uuid, socket);
                    continue;
                }

                try
                {
                    await socket.SendAsync(segment, WebSocketMessageType.Text, true, cancellationToken);
                }
                catch
                {
                    Remove(update.Uuid, socket);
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
