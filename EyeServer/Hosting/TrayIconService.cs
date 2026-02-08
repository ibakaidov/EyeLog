using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.Hosting;

namespace EyeServer.Hosting
{
    public sealed class TrayIconService : IHostedService
    {
        private const string TargetUrl = "https://looks.linka.su";
        private Thread _uiThread;
        private ApplicationContext _context;
        private NotifyIcon _icon;

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _uiThread = new Thread(() =>
            {
                _context = new ApplicationContext();
                _icon = new NotifyIcon
                {
                    Icon = SystemIcons.Application,
                    Text = GetDisplayName(),
                    Visible = true
                };
                _icon.Click += (sender, args) => OpenUrl();
                OpenUrl();
                Application.Run(_context);
            });

            _uiThread.SetApartmentState(ApartmentState.STA);
            _uiThread.IsBackground = true;
            _uiThread.Start();

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            if (_icon != null)
            {
                _icon.Visible = false;
                _icon.Dispose();
                _icon = null;
            }

            if (_context != null)
            {
                _context.ExitThread();
                _context = null;
            }

            return Task.CompletedTask;
        }

        private static void OpenUrl()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = TargetUrl,
                    UseShellExecute = true
                });
            }
            catch
            {
                // Intentionally ignored to keep the app silent.
            }
        }

        private static string GetDisplayName()
        {
            var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return string.Equals(language, "ru", StringComparison.OrdinalIgnoreCase)
                ? "LINKa глаз"
                : "EyeServer";
        }
    }
}
