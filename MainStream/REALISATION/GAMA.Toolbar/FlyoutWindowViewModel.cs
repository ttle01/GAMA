using GAMA.Client.Injection;
using GAMA.Tracing.Controllers;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace GAMA.Toolbar
{
    public class FlyoutWindowViewModel : INotifyPropertyChanged
    {
        public FlyoutMenuToken[] FilterDashboardsFor(AppEntry entry)
        {
            if (entry.IsDisabled) return new [] { new FlyoutMenuToken("Start", "Démarrer") };
            else
            {
                return entry.Dashboards.Concat(new[] { new FlyoutMenuToken("Exit", "Quitter") }).ToArray();
            }
        }

        public RelayCommand StartAppCommand { get; }
        public RelayCommand ExitAppCommand { get; }
        public RelayCommand OpenFormCommand { get; }

        private AppEntry _entry;
        private Dispatcher _mainThreadDispatcher;
        public FlyoutWindowViewModel(AppEntry entry, Dispatcher mainThreadDispatcher)
        {
            Tracer.TraceInfoStart($"{nameof(entry)}:{entry}");
            _entry = entry;
            _mainThreadDispatcher = mainThreadDispatcher;
            StartAppCommand = new(p => !string.IsNullOrWhiteSpace(_entry.ShortcutPath), p => Task.Run(()=>StartApp(_entry.ShortcutPath)));
            ExitAppCommand = new(p => true, p => Task.Run(() => ExitApp(_entry.ProcessId)));
            OpenFormCommand = new(p => true, formToken => Task.Run(() => OpenForm(_entry.ProcessId, formToken as FormToken)));
            Tracer.TraceInfoEnd();
        }

        private readonly AppTrayClient _clientComService = new AppTrayClient();
        public void OpenForm(int processId, FormToken formToken)
        {
            try
            {
                Tracer.TraceInfoStart($"{nameof(processId)}:{processId}, {nameof(formToken)}:{formToken}");
                _clientComService.OpenFormAgent.RequestExecution(processId, formToken);
            }
            catch (Exception ex)
            {
                var message = $"Une error est survenue lors de la demande d'ouverture de la forme {formToken.FormName} pour le processus {processId}.{Environment.NewLine}{ex}";
                Tracer.TraceError(message);

                _mainThreadDispatcher.BeginInvoke(new Action(() =>
                {
                    MessageBox.Show(message);
                }), DispatcherPriority.ApplicationIdle);

            }
            finally
            {
                Tracer.TraceInfoEnd();
            }
        }

        private void ExitApp(int processId)
        {
            Tracer.TraceInfoStart($"{nameof(processId)}:{processId}");
            var processToKill = Process.GetProcessById(processId);
            processToKill?.Kill();
            _entry.IsDisabled = true;
            Tracer.TraceInfoEnd($"{nameof(AppEntry.IsDisabled)}:{_entry?.IsDisabled}");
        }

        private void StartApp(string shortcutPath)
        {
            Tracer.TraceInfoStart($"{nameof(shortcutPath)}:{shortcutPath}");
            if (File.Exists(shortcutPath))
            {
                Process.Start(shortcutPath);
            }
            else
            {
                Tracer.TraceWarning($"Shortcut not found. {shortcutPath}");
            }
            Tracer.TraceInfoEnd();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void NotifyPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
        }

    }
}
