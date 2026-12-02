using GAMA.Client.Injection;
using GAMA.Mediator;
using GAMA.Tracing;
using GAMA.Tracing.Controllers;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GAMA.Client
{
    public class ApplicationSetup : IDisposable
    {
        public enum AsyncWatermark
        {
            OnStartup,
            Initialize
        }

        private const string DefaultLogFileName = "GAMA_Client_Trace.log";
        private const string AppenderName = "LogFileAppender";
        private readonly AppContext _appContext;
        private readonly IAppSettingsSerializer _appSettingsSerializer;
        private readonly IMediatorStandAlone _mediator;
        private ConnectionStateItem _currentConnectionState = new ConnectionStateItem(ConnectionState.Disconnected, null);
        public ApplicationSetup(AppContext appContext)
        {
            if(!string.IsNullOrWhiteSpace(appContext?.AppName))
            {
                Log4NetUtils.ChangeConfiguredLog4NetFileName(AppenderName, $"{appContext.AppName}_{DefaultLogFileName}");
            }
            Log4NetUtils.InitializeLog4Net();

            _appContext = appContext;
            _appSettingsSerializer = new AppSettingsSerializer();
            _mediator = new MediatorStandAlone(es => 
            { 
                _currentConnectionState.Update(es);
                AddOrReplaceConnectionStateResponse(); 
            }, OnSecurityChanged);

            appContext.Startup += OnStartup;
            appContext.Exit += OnExit;
        }

        private ISynchronizeInvoke _mainThreadDispatcher;
        private async void OnStartup(object sender, StartupEventArgs e)
        {
            Logger.Instance.LogApplicationStartStop(Dns.GetHostName(), true);
            Tracer.TraceInfoStart($"{string.Join(",", e.Args)}");
            _mainThreadDispatcher = SynchronizeObjectFactory.Create();

            if (!AppMutex.IsAlreadyStarted())
            {
                Tracer.TraceInfo("L'application n'est pas encore démarrée.");
                await Initialize(e.Args);
            }
            else
            {
                NotifyShowMessage("L'application est déjà démarrée.");
                _appContext.Shutdown();
            }

            Tracer.TraceInfoEnd($"{AsyncWatermark.OnStartup}");
        }

        private IAppSettings _appSettings;
        private async Task Initialize(string[] args)
        {
            try
            {
                Tracer.TraceInfoStart(string.Join(",", args));
                _appSettings = _appSettingsSerializer.GetFromJsonFile();
                if(string.IsNullOrWhiteSpace(_appContext?.AppName))
                {
                    Tracer.TraceInfo($"Les logs seront écris dans le fichier de l'application {_appSettings?.AppToken?.Name}");
                    Log4NetUtils.SwitchLogFile(AppenderName, $"{_appSettings?.AppToken?.Name}_{DefaultLogFileName}");
                }

                InitializeNotifyIcon();
                AddOrReplaceConnectionStateResponse();
                _appTrayServer.StartListening();

                Application.ThreadException += OnUnhandledException;
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledCurrentDomainException;

                await _mediator.Initialize(_appSettings, AuthenticationSettings.Get(args), OnMediatorInitializationCompleted);
            }
            catch (Exception ex)
            {
                NotifyException(ex, true);
            }
            finally
            {
                Tracer.TraceInfoEnd($"{AsyncWatermark.Initialize}");
            }
        }

        private void OnSecurityChanged()
        {
            Tracer.TraceInfoStart();

            _currentConnectionState.RefreshAuthorization();
            AddOrReplaceConnectionStateResponse();

            _notifyIcon?.RefreshAuthorization();

            Tracer.TraceInfoEnd();
        }

        private void OnMediatorInitializationCompleted()
        {
            Tracer.TraceInfoStart();

            var _formTokens = _appSettings.FormTokens;

            foreach (var formToken in _formTokens.Where(t => t.ShowAtStartup && _mediator.FunctionHasAuthorization(t.AuthorizationToken)))
            {
                try
                {
                    Tracer.TraceInfo($"{formToken}");
                    OpenShowAtStartup(formToken);
                }
                catch(Exception ex)
                {
                    NotifyException(ex, false);
                }
            }

            try 
            {
                Tracer.TraceInfo("Montrer le tooltip sur l'icone.");
                _currentConnectionState.InitializeFormsAuthorization(_formTokens, formToken => _mediator.FunctionHasAuthorization(formToken.AuthorizationToken));
                _notifyIcon.AddFormsToMenu(_formTokens, formToken => _mediator.OpenForm(formToken), formToken => _mediator.FunctionHasAuthorization(formToken.AuthorizationToken));
                _notifyIcon.ShowBalloonTip(3000, _appSettings.AppToken.Name, $"L'application {_appSettings.AppToken.Name} est démarrée.", System.Windows.Forms.ToolTipIcon.Info);

                AddOrReplaceConnectionStateResponse();
                AddOrReplaceMenuItemsResponse();
                AddOrReplaceOpenFormActionResponse();
            }
            catch (Exception ex)
            {
                NotifyException(ex, false);
            }
            finally
            {
                Tracer.TraceInfoEnd();
            }
        }

        private void OpenShowAtStartup(FormToken token)
        {
            Tracer.TraceInfoStart($"{nameof(token)}:{token}");

            _mainThreadDispatcher.Invoke(new Action(() => _mediator.OpenForm(token)), new object[0]);

            Tracer.TraceInfoEnd();
        }

        private System.Windows.Forms.NotifyIcon _notifyIcon;
        private readonly NotifyIconBuilder _notifyIconBuilder = new NotifyIconBuilder();
        private void InitializeNotifyIcon()
        {
            Tracer.TraceInfoStart();

            _notifyIcon = _notifyIconBuilder.Build(_appSettings.AppToken.AppIcon,
                                                   _appSettings.AppToken.Name,
                                                   _appSettings.FormTokens,
                                                   token => _mediator.OpenForm(token),
                                                   () => _appContext.Shutdown());
 
            Tracer.TraceInfoEnd();
        }

        private AppTrayServer _appTrayServer = new AppTrayServer();
        private void AddOrReplaceConnectionStateResponse()
        {
            Tracer.TraceInfoStart();

            var item = new AppTrayConnectionStateItem(Process.GetCurrentProcess().Id, _appSettings.AppToken, AppDomain.CurrentDomain.BaseDirectory, _currentConnectionState);
            _appTrayServer.AddOrReplaceResponse(AppTrayCommands.GetCommunicationState, new AppTrayComResponse(toPost: item));

            Tracer.TraceInfoEnd();
        }

        private void AddOrReplaceMenuItemsResponse()
        {
            Tracer.TraceInfoStart();

            var menuItems = new AppTrayMenuItem(Process.GetCurrentProcess().Id, _appSettings.AppToken, _appSettings.FormTokens, AppDomain.CurrentDomain.BaseDirectory);
            _appTrayServer.AddOrReplaceResponse(AppTrayCommands.GetMenuItem, new AppTrayComResponse(toPost: menuItems));

            Tracer.TraceInfoEnd();
        }

        private void AddOrReplaceOpenFormActionResponse()
        {
            Tracer.TraceInfoStart();

            _appTrayServer.AddOrReplaceResponse(AppTrayCommands.OpenForm, new AppTrayComResponse(executeMessage: m => _mediator.OpenForm(m.Parameters as FormToken)));

            Tracer.TraceInfoEnd();
        }

        private void OnUnhandledCurrentDomainException(object sender, UnhandledExceptionEventArgs e)
        {
            Tracer.TraceInfoStart();

            NotifyException((Exception)e.ExceptionObject);

            Tracer.TraceInfoEnd();
        }

        private void OnUnhandledException(object sender, ThreadExceptionEventArgs e)
        {
            Tracer.TraceInfoStart();

            NotifyException(e.Exception);

            Tracer.TraceInfoEnd();
        }

        private void NotifyException(Exception ex, bool forceShotDown = false)
        {
            Tracer.TraceInfoStart($"{nameof(forceShotDown)}:{forceShotDown}, {ex}");

            _mainThreadDispatcher.Invoke(new Action(() =>
            {
                Tracer.TraceError(ex.ToString());
                Logger.Instance.LogApplicationMessage(Dns.GetHostName(), "Une erreur critique s'est produite durant l'exécution du service, voir les traces de diagnostic pour les détails.");
                var title = forceShotDown ? "Erreur Fatale" : "Erreur";
                MessageBoxEx.ShowTopMost($"{ex.Message} Contactez votre administrateur.", title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                if (forceShotDown) { _appContext.Shutdown(); }
            }), new object[0]);

            Tracer.TraceInfoEnd();
        }

        private void NotifyShowMessage(string message)
        {
            _mainThreadDispatcher.Invoke(new Action(() =>
            {
                Tracer.TraceInfo(message);
                MessageBoxEx.ShowTopMost(message, "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }), new object[0]);
        }

        private void OnExit(object sender, ExitEventArgs e)
        {
            Tracer.TraceInfoStart();
            Logger.Instance.LogApplicationStartStop(Dns.GetHostName(), false);

            Dispose();

            Tracer.TraceInfoEnd();

        }

        #region IDisposable

        private bool _isAlreadyDisposed;

        protected virtual void Dispose(bool disposing)
        {
            if (!_isAlreadyDisposed)
            {
                Tracer.TraceInfoStart();
                if (disposing)
                {
                    Application.ThreadException -= OnUnhandledException;
                    AppDomain.CurrentDomain.UnhandledException -= OnUnhandledCurrentDomainException;
                    _appContext.Startup -= OnStartup;
                    _appContext.Exit -= OnExit;

                    _mediator?.Dispose();
                    _notifyIcon?.Dispose();
                }

                _isAlreadyDisposed = true;
                Tracer.TraceInfoEnd();
            }
        }

        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        #endregion
    }
}
