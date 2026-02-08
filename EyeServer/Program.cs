using System;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using EyeServer.Hosting;
using EyeServer.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace EyeServer
{
    internal static class Program
    {
        private const int Port = 8120;
        private static readonly bool DebugLogging =
            IsEnabled("EYESERVER_DEBUG") || IsEnabled("EYELOG_DEBUG");

        public static int Main(string[] args)
        {
            var certificateService = new CertificateService();
            X509Certificate2 certificate;
            try
            {
                certificate = certificateService.GetOrCreateCertificate();
                Log("Certificate ready.");
            }
            catch
            {
                Log("Certificate failed.");
                return 0;
            }

            var host = new WebHostBuilder()
                .UseContentRoot(Directory.GetCurrentDirectory())
                .UseKestrel(options =>
                {
                    options.ListenAnyIP(Port, listen => listen.UseHttps(certificate));
                })
                .ConfigureLogging(logging => logging.ClearProviders())
                .UseStartup<Startup>()
                .Build();

            try
            {
                host.Start();
                Log("Host started.");
            }
            catch (Exception ex) when (PortGuard.IsAddressInUse(ex))
            {
                return 0;
            }
            catch (Exception ex)
            {
                Log("Host start failed: " + ex);
                return 0;
            }

            host.WaitForShutdown();
            return 0;
        }

        private static bool IsEnabled(string variableName)
        {
            return string.Equals(Environment.GetEnvironmentVariable(variableName), "1", StringComparison.Ordinal);
        }

        private static void Log(string message)
        {
            if (!DebugLogging)
            {
                return;
            }

            try
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "EyeServer",
                    "logs");

                Directory.CreateDirectory(dir);
                var path = Path.Combine(dir, "startup.log");
                File.AppendAllText(path, DateTime.Now.ToString("s") + " " + message + Environment.NewLine);
            }
            catch
            {
                // keep silent
            }
        }
    }
}
