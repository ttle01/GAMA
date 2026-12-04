using System;
using System.IO;
using System.Linq;
using System.Text;

namespace Gama.Watchdog.Maintenance
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            try
            {
                Guid operation;
                if (args.Length != 4 || (args[0] != "begin" && args[0] != "end") || !WatchdogConfiguration.IsAbsolutePath(args[1]) || !Guid.TryParse(args[3], out operation) || operation == Guid.Empty)
                    throw new ArgumentException("Usage: GAMA.Watchdog.Maintenance.exe begin|end <absolute-config-path> <application-id> <operation-guid>");
                var config = WatchdogConfiguration.Load(args[1]);
                var app = config.Applications.Single(a => string.Equals(a.Id, args[2], StringComparison.OrdinalIgnoreCase));
                using (var gate = WindowsSupport.CreateGate(app.Id, config.UserSid))
                {
                    if (!WindowsSupport.Enter(gate, 30000)) throw new TimeoutException("Maintenance gate is busy.");
                    try
                    {
                        File.GetAttributes(config.MaintenanceRoot);
                        var path = config.LockPath(app);
                        if (args[0] == "begin")
                        {
                            using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
                            using (var writer = new StreamWriter(file, Encoding.UTF8))
                                writer.WriteLine(operation.ToString("D"));
                        }
                        else
                        {
                            if (!Guid.TryParse(File.ReadAllText(path).Trim(), out Guid owner) || owner != operation)
                                throw new InvalidDataException("Maintenance lock belongs to a different or incomplete operation.");
                            File.Delete(path);
                        }
                    }
                    finally { gate.ReleaseMutex(); }
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                WindowsSupport.Log("Maintenance: " + ex, System.Diagnostics.EventLogEntryType.Error);
                return 1;
            }
        }
    }
}
