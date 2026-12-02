using GAMA.Client.Injection;
using GAMA.Tracing.Controllers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace GAMA.Toolbar
{
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        private Orientation _orientation = GetDefaultOrientation();
        public Orientation Orientation
        {
            get => _orientation;
            set
            {
                _orientation = value;
                NotifyPropertyChanged();
            }
        }

        private static Orientation GetDefaultOrientation()
        {
            Orientation orientation;
            Enum.TryParse<Orientation>(ConfigurationManager.AppSettings["Orientation"], out orientation);
            return orientation;
        }

        public RelayCommand ToggleOrientationCommand { get; }
        public void ToggleOrientation()
        {
            Tracer.TraceInfoStart();
            Orientation = Orientation == Orientation.Horizontal ? Orientation.Vertical : Orientation.Horizontal;
            Tracer.TraceInfoEnd();
        }

        public ObservableCollection<AppEntry> Apps { get; private set; } = new()
        {
        };
        public ICollectionView AppsView { get; }

        private readonly AppTrayClient _trayAppClient = new();
        public MainWindowViewModel()
        {
            Tracer.TraceInfoStart();
            
            AppsView = CollectionViewSource.GetDefaultView(Apps);
            AppsView.SortDescriptions.Clear();
            AppsView.SortDescriptions.Add(new SortDescription(nameof(AppEntry.PriorityOrder), ListSortDirection.Ascending));
            AppsView.SortDescriptions.Add(new SortDescription(nameof(AppEntry.Id), ListSortDirection.Ascending));

            _ = InitializeAppTray();
            ToggleOrientationCommand = new RelayCommand(p => true, p => ToggleOrientation());

            Tracer.TraceInfoEnd();
        }

        private static DispatcherTimer _timer;
        private async Task InitializeAppTray()
        {
            Tracer.TraceInfoStart();
            await UpdateAppTray(true);

            _timer = new DispatcherTimer(TimeSpan.FromSeconds(3), DispatcherPriority.Background, OnTimerTick, Application.Current.Dispatcher);
            _timer.Start();
            Tracer.TraceInfoEnd();
        }

        private async void OnTimerTick(object sender, EventArgs e)
        {
            await UpdateAppTray();

            if (Application.Current.MainWindow is GAMA.Toolbar.MainWindow window)
            {
                window.ActivateWindow(); 
            }

        }

        private async Task UpdateAppTray(bool isFirstTime = false)
        {
            if (isFirstTime) { Tracer.TraceInfoStart(); };
            if (_timer != null)
            {
                _timer.IsEnabled = false;
            }

            try
            {
                await UpdateApps();
                foreach (var app in Apps)
                {
                    app.BeginUpdate();
                    app.IsDisabled = true;
                    app.Dashboards = new FlyoutMenuToken[0];
                }

                var appById = Apps.ToDictionary(a => a.Id);
                await UpdateRequestAppTrayMenuItems(appById, isFirstTime);
            }
            catch (Exception ex)
            {
                Tracer.TraceError(ex.ToString());
            }
            finally
            {               
                foreach (var app in Apps)
                {
                    app.EndUpdate();
                }
                if (_timer != null)
                {
                    _timer.IsEnabled = true;
                }
                if (isFirstTime)
                {
                    Tracer.TraceInfoEnd();
                }
                AppsView.Refresh();
            }
        }

        private async Task UpdateRequestAppTrayMenuItems(Dictionary<string, AppEntry> appById, bool isFirstTime)
        {
            var items = await Task.Run(() => _trayAppClient.MenuAgent.RequestItems<AppTrayMenuItem>());
            foreach (var item in items)
            {
                AppEntry entry = null;
                var appName = GetAppName(item);
                appById.TryGetValue(appName, out entry);
                if (entry != null)
                {
                    entry.ProcessId = item.ProcessId;
                    entry.Dashboards = item.FormTokens.Select(ft => new FormFlyoutMenuToken(ft)).ToArray();
                    if (isFirstTime)
                    {
                        Tracer.TraceInfo($"{nameof(entry)}->{item.ProcessId}:{string.Join(",", entry.Dashboards.Select(d => $"{d.Key}/{d.DisplayText}"))}");
                    }
                }
                else
                {
                    Tracer.TraceWarning($"Item de menu {item.AppToken.Name} n'est pas implémenté");
                }
            }
            await UpdateRequestAppTrayConnectionStateItems(appById);
        }

        private async Task UpdateRequestAppTrayConnectionStateItems(Dictionary<string, AppEntry> appById)
        {
            var items = await Task.Run(() => _trayAppClient.ConnectionStateAgent.RequestItems<AppTrayConnectionStateItem>());
            foreach (var item in items)
            {
                AppEntry entry = null;
                var appName = GetAppName(item);
                appById.TryGetValue(appName, out entry);
                if (entry != null)
                {
                    entry.ProcessId = item.ProcessId;
                    entry.ChangeState(item.ConnectionState);
                    entry.IsDisabled = false;
                }
                else
                {
                    Tracer.TraceWarning($"Item de menu {item.AppToken.Name} n'est pas implémenté");
                }
            }
        }

        private string GetAppName(AppTrayItem item)
        {
            var appName = GetAppNameFromAppPath(item.Location);
            if (string.IsNullOrWhiteSpace(appName))
            {
                appName = item.AppToken?.Name ?? "";
            }

            if(string.IsNullOrWhiteSpace(appName))
            {
                Tracer.TraceInfo($"Aucun nom d'application extrait pour {nameof(AppTrayMenuItem.ProcessId)}:{item.ProcessId}, {nameof(AppTrayMenuItem.AppToken)}:{item.AppToken}, {nameof(AppTrayMenuItem.Location)}:{item.Location}");
            }

            return appName;
        }

        private async Task UpdateApps()
        {
            //Pour valider les couleurs.
            var installed = await Task.Run(()=>GetShortcutsPerApp());

            RemoveUninstallApps(installed);
            AddNewInstalledApps(installed);
        }

        private void AddNewInstalledApps(Dictionary<string, string> installed)
        {
            var appById = Apps.ToDictionary(a => a.Id);
            var newApps = installed.Where(a => !appById.Keys.Contains(a.Key, StringComparer.OrdinalIgnoreCase)).Distinct().ToList();
            foreach (var app in newApps)
            {
                var entry = AppEntryFactory.Create(app.Key);
                if (entry != null)
                {
                    Tracer.TraceInfo($"Ajout de {nameof(entry.Id)}:{entry.Id}");
                    appById.Add(entry.Id, entry);
                    Apps.Add(entry);
                }
            }

            foreach (var app in installed)
            {
                AppEntry entry = null;
                if (appById.TryGetValue(app.Key, out entry))
                {
                    entry.ShortcutPath = app.Value;
                }
            }
        }

        private void RemoveUninstallApps(Dictionary<string, string> installed)
        {
            var appById = Apps.ToDictionary(a => a.Id);
            var uninstalledIds = Apps.Select(a => a.Id).Where(id => !installed.Keys.Contains(id, StringComparer.OrdinalIgnoreCase)).Distinct().ToList();
            foreach (var id in uninstalledIds)
            {
                AppEntry entry = null;
                if (appById.TryGetValue(id, out entry))
                {
                    Tracer.TraceInfo($"Suppression de {nameof(entry.Id)}:{entry.Id}");
                    Apps.Remove(entry);
                }
            }
        }

        private Dictionary<string, string> GetShortcutsPerApp()
        {
            Tracer.TraceInfoStart();
            var shortcutsPerApp = GetAllInstalledShortcutsPerApp();
            var shortcutsPerInstalledApp = GetAllShortcutsPerInstalledApp();

            var missingApps = shortcutsPerInstalledApp.Keys.Where(n => !shortcutsPerApp.Keys.Contains(n, StringComparer.OrdinalIgnoreCase));
            foreach (string app in missingApps)
            {
                shortcutsPerApp.Add(app, shortcutsPerInstalledApp[app]);
            }

            Tracer.TraceInfoEnd($"{nameof(shortcutsPerApp)}:{string.Join(",", shortcutsPerApp.Select(sa => $"{sa.Key}/{sa.Value}"))}");
            return shortcutsPerApp;
        }

        private Dictionary<string, string> GetAllInstalledShortcutsPerApp()
        {
            string userStartMenuPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "GAMA");
            string allUsersStartMenuPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "GAMA");
            Tracer.TraceInfoStart($"{nameof(userStartMenuPath)}:{userStartMenuPath}, {nameof(allUsersStartMenuPath)}:{allUsersStartMenuPath}");

            var shortcutsPerApp = new Dictionary<string, string>();
            var shortcutFiles = new List<string>();

            if (Directory.Exists(userStartMenuPath))
            {
                shortcutFiles.AddRange(Directory.GetFiles(userStartMenuPath, "*.lnk"));
            }

            if (Directory.Exists(allUsersStartMenuPath))
            {
                shortcutFiles.AddRange(Directory.GetFiles(allUsersStartMenuPath, "*.lnk"));
            }

            foreach (var shortcut in shortcutFiles)
            {
                var appName = GetAppNameFromClientName(Path.GetFileNameWithoutExtension(shortcut));
                if (!string.IsNullOrWhiteSpace(appName))
                {
                    shortcutsPerApp.Add(appName, shortcut);
                }
            }

            Tracer.TraceInfoEnd($"{nameof(shortcutsPerApp)}:{string.Join(",", shortcutsPerApp.Select(sa=>$"{sa.Key}/{sa.Value}"))}");
            return shortcutsPerApp;
        }

        private Dictionary<string, string> GetAllShortcutsPerInstalledApp()
        {
            string installedAppsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "STM");
            Tracer.TraceInfoStart($"{nameof(installedAppsPath)}:{installedAppsPath}");
            var installedApps = Directory.GetFiles(installedAppsPath, "GAMA.Client.exe", SearchOption.AllDirectories);
            var shortcutsPerApp =
                from app in installedApps
                let appPath = Path.GetDirectoryName(app)
                let appName = GetAppNameFromAppPath(appPath)
                let shortcut = Directory.GetFiles(appPath, "*.lnk").FirstOrDefault()
                where !string.IsNullOrWhiteSpace(shortcut) && !string.IsNullOrWhiteSpace(appName)
                select new { AppName = appName, Shortcut = shortcut };

            Tracer.TraceInfoEnd($"{nameof(shortcutsPerApp)}:{string.Join(",", shortcutsPerApp.Select(sa => $"{sa.AppName}/{sa.Shortcut}"))}");
            return shortcutsPerApp.ToDictionary(a => a.AppName, a => a.Shortcut);
        }

        private string GetAppNameFromAppPath(string appPath)
        {
            Tracer.TraceInfoStart($"{nameof(appPath)}:{appPath}");
            var clientAppName = GetClientAppNameFromAppPath(appPath);
            Tracer.TraceInfoEnd($"{nameof(clientAppName)}:{clientAppName}");
            return GetAppNameFromClientName(clientAppName);
        }

        private string GetClientAppNameFromAppPath(string appPath)
        {
            Tracer.TraceInfo($"Début/Fin - {nameof(appPath)}:{appPath}");
            return Path.GetFileName(appPath.TrimEnd(Path.DirectorySeparatorChar));
        }

        private string GetAppNameFromClientName(string clientAppName)
        {
            Tracer.TraceInfoStart($"{nameof(clientAppName)}:{clientAppName}");
            //Le nom de app gama sera [APP].Client[.Suffix] et on veut [APP][Suffix]. Le suffix est optionel.
            var parts = clientAppName.Split('.');
            var appName = "";
            var suffix = "";
            if (parts.Length > 1)
            {
                appName = parts[0].ToUpper();
                if (parts.Length > 2)
                {
                    suffix = parts[2];
                }
            }

            var fullAppName = $"{appName}{suffix}";
            Tracer.TraceInfoEnd($"{nameof(fullAppName)}:{fullAppName}");
            return fullAppName;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void NotifyPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
