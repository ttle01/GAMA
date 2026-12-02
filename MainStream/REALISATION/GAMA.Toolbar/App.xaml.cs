using GAMA.Tracing;
using GAMA.Tracing.Controllers;
using System.Configuration;
using System.Diagnostics;
using System.Threading;
using System.Windows;

namespace GAMA.Toolbar
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            if (!CanStart())
            {
                var message = $"L'application {Process.GetCurrentProcess().ProcessName} est déjà en exécution sur cette machine.";
                var caption = $"Erreur";
                Tracer.TraceInfo(message);
                MessageBox.Show(message, caption, MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
            else
            {
                Tracer.TraceInfo($"L'application {Process.GetCurrentProcess().ProcessName} démarre.");
                Log4NetUtils.InitializeLog4Net();
                InitializeHeight();
            }
        }

        private void InitializeHeight()
        {
            double height;
            double.TryParse(ConfigurationManager.AppSettings["Height"] ?? "20", out height);
            Application.Current.Resources["ChipButtonHeight"] = height;
        }

        private static Mutex _mutex;
        private bool CanStart()
        {
            bool canCreateNew;
            var processName = Process.GetCurrentProcess().ProcessName;
            Tracer.TraceInfoStart($"{nameof(processName)}:{processName}");
            _mutex = new Mutex(true, processName, out canCreateNew);

            Tracer.TraceInfoEnd($"{nameof(canCreateNew)}:{canCreateNew}");

            return canCreateNew;
        }

    }
}
