using System;
using System.Windows.Forms;
namespace GAMA.Client
{
    internal static class Program
    {
        
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            UxThemeHelper.ApplyThemeAppProperties();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.Run(new AppContext(args));
        }
    }
}
