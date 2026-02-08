using System.Reflection;
using System.Threading.Tasks;
using EyeServer.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;

namespace EyeServer.Endpoints
{
    public static class HealthEndpoints
    {
        public static void MapHealth(this IApplicationBuilder app)
        {
            app.Map("/health", builder =>
            {
                builder.Run(async context =>
                {
                    var response = new HealthResponse
                    {
                        Status = "ok",
                        Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0"
                    };

                    var json = JsonConvert.SerializeObject(response);
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsync(json);
                });
            });
        }
    }
}
