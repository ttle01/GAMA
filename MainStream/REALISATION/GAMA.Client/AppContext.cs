using GAMA.Client.Injection;
using System;
using System.Windows.Forms;
namespace GAMA.Client
{
    public class AppContext : ApplicationContext
    {
        public Action<object, StartupEventArgs> Startup;
        public Action<object, ExitEventArgs> Exit;
        public string AppName { get; }
        
        private readonly IWinFormsApp _app;
        private readonly string[] _args;
        public AppContext(string[] args)
        {
            _args = args;
            _app = new WinFormsAppAdapter();
            AppName = AuthenticationSettings.Get(args).AppName;

            //Pour savoir quand l'app est active de façon a avoir accès au thread UI.
            _app.Idle += Application_Idle;
        }

        private ApplicationSetup _setup;
        private void Application_Idle(object sender, EventArgs e)
        {
            _app.Idle -= Application_Idle;
            _setup = new ApplicationSetup(this);
            OnStartup(_args);
        }

        private void OnStartup(string[] args)
        {
            Console.WriteLine("Application started.");
            Startup?.Invoke(this, new StartupEventArgs(args));
        }

        protected override void ExitThreadCore()
        {
            // Equivalent to WPF App.Exit
            Console.WriteLine("Application exiting...");
            base.ExitThreadCore();
            Exit?.Invoke(this, new ExitEventArgs());
        }

        public void Shutdown()
        {
            // Equivalent to App.Shutdown()
            _app.Exit();
        }
    }

}
