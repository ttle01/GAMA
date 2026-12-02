using GAMA.Tracing.Controllers;
using System.Diagnostics;
using System.Linq;

namespace GAMA.Client
{
    public static class AppMutex
    {
        public static bool IsAlreadyStarted()
        {
            Tracer.TraceInfoStart();

            var currentProcess = Process.GetCurrentProcess();
            var filePath = currentProcess.MainModule.FileName;
            bool isAlreadyStarted = Process.GetProcessesByName("GAMA.Client").Where(p => p.Id != currentProcess.Id).Any(p => p.MainModule.FileName == filePath);
            Tracer.TraceInfoEnd($"Chemin du processus courant ({currentProcess.Id}): {filePath}.", $"{nameof(isAlreadyStarted)}");

            return isAlreadyStarted;
        }
    }
}
