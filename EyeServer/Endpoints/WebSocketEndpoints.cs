using EyeServer.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace EyeServer.Endpoints
{
    public static class WebSocketEndpoints
    {
        public static void MapWebSockets(this IApplicationBuilder app)
        {
            app.Map("/track", builder =>
            {
                builder.Run(context =>
                {
                    var handler = context.RequestServices.GetRequiredService<TrackWebSocketHandler>();
                    return handler.HandleAsync(context);
                });
            });

            app.Map("/gaze", builder =>
            {
                builder.Run(context =>
                {
                    var handler = context.RequestServices.GetRequiredService<GazeWebSocketHandler>();
                    return handler.HandleAsync(context);
                });
            });
        }
    }
}
