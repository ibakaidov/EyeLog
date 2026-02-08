using System;
using System.IO;
using System.Threading.Tasks;
using EyeServer.Models;
using EyeServer.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;

namespace EyeServer.Endpoints
{
    public static class SessionsEndpoints
    {
        public static void MapSessions(this IApplicationBuilder app)
        {
            app.Map("/sessions", builder =>
            {
                builder.Run(async context =>
                {
                    var path = context.Request.Path.Value ?? string.Empty;
                    if (string.IsNullOrEmpty(path) || path == "/")
                    {
                        await HandleRoot(context);
                        return;
                    }

                    var segments = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    if (segments.Length == 1)
                    {
                        await HandleSession(context, segments[0]);
                        return;
                    }

                    if (segments.Length == 2 &&
                        string.Equals(segments[1], "heartbeat", StringComparison.OrdinalIgnoreCase))
                    {
                        await HandleHeartbeat(context, segments[0]);
                        return;
                    }

                    context.Response.StatusCode = 404;
                });
            });
        }

        private static async Task HandleRoot(HttpContext context)
        {
            if (!HttpMethods.IsPost(context.Request.Method))
            {
                context.Response.StatusCode = 405;
                return;
            }

            var body = await ReadBodyAsync(context);
            if (string.IsNullOrWhiteSpace(body))
            {
                context.Response.StatusCode = 400;
                return;
            }

            SessionCreateRequest request;
            try
            {
                request = JsonConvert.DeserializeObject<SessionCreateRequest>(body);
            }
            catch
            {
                context.Response.StatusCode = 400;
                return;
            }

            if (request == null)
            {
                context.Response.StatusCode = 400;
                return;
            }

            var registry = context.RequestServices.GetRequiredService<SessionRegistry>();
            var trackBroadcaster = context.RequestServices.GetRequiredService<TrackBroadcaster>();
            var gazeBroadcaster = context.RequestServices.GetRequiredService<GazeBroadcaster>();
            SessionCreateResult result;
            try
            {
                result = registry.Create(request);
            }
            catch
            {
                context.Response.StatusCode = 400;
                return;
            }

            if (result.ReplacedSessionId.HasValue)
            {
                _ = trackBroadcaster.RemoveSessionAsync(result.ReplacedSessionId.Value);
                _ = gazeBroadcaster.RemoveSessionAsync(result.ReplacedSessionId.Value);
            }

            var response = new SessionResponse { SessionId = result.SessionId };
            var json = JsonConvert.SerializeObject(response);
            context.Response.StatusCode = 201;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(json);
        }

        private static async Task HandleSession(HttpContext context, string sessionIdRaw)
        {
            if (!Guid.TryParse(sessionIdRaw, out var sessionId))
            {
                context.Response.StatusCode = 400;
                return;
            }

            if (!HttpMethods.IsPut(context.Request.Method))
            {
                context.Response.StatusCode = 405;
                return;
            }

            var body = await ReadBodyAsync(context);
            if (string.IsNullOrWhiteSpace(body))
            {
                context.Response.StatusCode = 400;
                return;
            }

            SessionUpdateRequest request;
            try
            {
                request = JsonConvert.DeserializeObject<SessionUpdateRequest>(body);
            }
            catch
            {
                context.Response.StatusCode = 400;
                return;
            }

            if (request == null)
            {
                context.Response.StatusCode = 400;
                return;
            }

            var registry = context.RequestServices.GetRequiredService<SessionRegistry>();
            bool updated;
            try
            {
                updated = registry.TryUpdate(sessionId, request);
            }
            catch
            {
                context.Response.StatusCode = 400;
                return;
            }

            if (!updated)
            {
                context.Response.StatusCode = 404;
                return;
            }

            context.Response.StatusCode = 204;
        }

        private static Task HandleHeartbeat(HttpContext context, string sessionIdRaw)
        {
            if (!Guid.TryParse(sessionIdRaw, out var sessionId))
            {
                context.Response.StatusCode = 400;
                return Task.CompletedTask;
            }

            if (!HttpMethods.IsPost(context.Request.Method))
            {
                context.Response.StatusCode = 405;
                return Task.CompletedTask;
            }

            var registry = context.RequestServices.GetRequiredService<SessionRegistry>();
            if (!registry.TryHeartbeat(sessionId))
            {
                context.Response.StatusCode = 404;
                return Task.CompletedTask;
            }

            context.Response.StatusCode = 204;
            return Task.CompletedTask;
        }

        private static async Task<string> ReadBodyAsync(HttpContext context)
        {
            if (context.Request.Body == null)
            {
                return null;
            }

            using (var reader = new StreamReader(context.Request.Body))
            {
                return await reader.ReadToEndAsync();
            }
        }
    }
}
