using System;
using EyeServer.Endpoints;
using EyeServer.Hosting;
using EyeServer.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace EyeServer
{
    public sealed class Startup
    {
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton(new SessionOptions(
                TimeSpan.FromMinutes(2),
                TimeSpan.FromMinutes(1)));
            services.AddSingleton<ISessionClock, SystemSessionClock>();
            services.AddSingleton<SessionRegistry>();
            services.AddSingleton<GazeBroadcaster>();
            services.AddSingleton<TrackBroadcaster>();
            services.AddSingleton<GazeWebSocketHandler>();
            services.AddSingleton<TrackWebSocketHandler>();
            services.AddHostedService<TrayIconService>();
            services.AddHostedService<GazeStreamService>();
            services.AddHostedService<SessionCleanupService>();
        }

        public void Configure(IApplicationBuilder app, IHostingEnvironment env)
        {
            app.UseWebSockets();

            app.MapHealth();
            app.MapSessions();
            app.MapWebSockets();

            app.Run(context =>
            {
                context.Response.StatusCode = 404;
                return context.Response.WriteAsync("Not Found");
            });
        }
    }
}
