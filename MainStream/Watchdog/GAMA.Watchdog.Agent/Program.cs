using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Threading;
using Newtonsoft.Json;

namespace Gama.Watchdog.Agent
{
    internal static class Program
    {
        private static void Main()
        {
            var session = Process.GetCurrentProcess().SessionId;
            using (var singleton = new Mutex(true, @"Local\GAMA.Watchdog.Agent", out bool created))
            {
                if (!created) return;
                while (true)
                {
                    var delay = 5;
                    try
                    {
                        WatchdogConfiguration config;
                        using (var pipe = new NamedPipeClientStream(".", WindowsSupport.PipeName, PipeDirection.InOut, PipeOptions.None, TokenImpersonationLevel.Impersonation))
                        {
                            pipe.Connect(5000);
                            WindowsSupport.VerifyServicePipe(pipe);
                            pipe.WriteByte(1);
                            pipe.Flush();
                            using (var reader = new StreamReader(pipe))
                                config = JsonConvert.DeserializeObject<WatchdogConfiguration>(reader.ReadLine());
                        }
                        if (config == null) throw new InvalidDataException("Service sent no configuration.");
                        config.Validate();
                        if (config.SessionId != session || !string.Equals(config.UserSid, WindowsIdentity.GetCurrent().User.Value, StringComparison.OrdinalIgnoreCase) || !WindowsSupport.IsSessionActive(session))
                            throw new UnauthorizedAccessException("Agent is not in the configured active user session.");
                        delay = config.PollSeconds;
                        foreach (var app in config.Applications)
                        {
                            try { Check(config, app, session); }
                            catch (Exception ex) { WindowsSupport.Log(app.Id + ": " + ex, EventLogEntryType.Error); }
                        }
                    }
                    catch (Exception ex) { WindowsSupport.Log("Agent: " + ex, EventLogEntryType.Error); }
                    Thread.Sleep(TimeSpan.FromSeconds(delay));
                }
            }
        }

        private static void Check(WatchdogConfiguration config, ApplicationConfiguration app, int session)
        {
            using (var gate = WindowsSupport.CreateGate(app.Id, config.UserSid))
            {
                if (!WindowsSupport.Enter(gate, 5000)) throw new TimeoutException("Maintenance gate is busy.");
                try
                {
                    if (!WindowsSupport.IsSessionActive(session) || Policy.IsMaintenanceLocked(config.MaintenanceRoot, config.LockPath(app)) ||
                        !Policy.AutostartEnabled(config.Resolve(app.Settings))) return;
                    var executable = config.Resolve(app.Executable);
                    foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(executable)))
                    {
                        using (process)
                        {
                            try
                            {
                                if (process.SessionId == session && string.Equals(process.MainModule.FileName, executable, StringComparison.OrdinalIgnoreCase)) return;
                            }
                            catch (InvalidOperationException) { }
                        }
                    }
                    Process.Start(new ProcessStartInfo(executable, app.Arguments ?? "") { WorkingDirectory = Path.GetDirectoryName(executable), UseShellExecute = false });
                }
                finally { gate.ReleaseMutex(); }
            }
        }
    }
}
