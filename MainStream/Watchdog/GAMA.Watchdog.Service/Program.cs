using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using Newtonsoft.Json;

namespace Gama.Watchdog.Service
{
    internal static class Program
    {
        private static void Main(string[] args)
        {
            if (args.Length != 1 || !WatchdogConfiguration.IsAbsolutePath(args[0]))
                throw new ArgumentException("Supply the absolute configuration path as the only argument.");
            ServiceBase.Run(new WatchdogService(args[0]));
        }
    }

    internal sealed class WatchdogService : ServiceBase
    {
        private readonly string configPath;
        private readonly string pipeName;
        private readonly ManualResetEvent stopping = new ManualResetEvent(false);
        private Thread worker;

        public WatchdogService(string configPath) : this(configPath, WindowsSupport.PipeName) { }
        internal WatchdogService(string configPath, string pipeName) { this.configPath = configPath; this.pipeName = pipeName; ServiceName = "GamaWatchdog"; }
        protected override void OnStart(string[] args)
        {
            WatchdogConfiguration.Load(configPath);
            stopping.Reset();
            worker = new Thread(Run) { IsBackground = true };
            worker.Start();
        }
        protected override void OnStop()
        {
            stopping.Set();
            if (worker != null && !worker.Join(TimeSpan.FromSeconds(10)))
                WindowsSupport.Log("Service worker did not stop in time.", EventLogEntryType.Error);
        }
        private void Run()
        {
            while (!stopping.WaitOne(0))
            {
                try
                {
                    var config = WatchdogConfiguration.Load(configPath);
                    var security = new PipeSecurity();
                    security.SetAccessRuleProtection(true, false);
                    security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(config.UserSid), PipeAccessRights.ReadWrite, AccessControlType.Allow));
                    security.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
                    using (var pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 4096, 4096, security))
                    {
                        var pending = pipe.BeginWaitForConnection(null, null);
                        if (WaitHandle.WaitAny(new[] { pending.AsyncWaitHandle, stopping }) != 0) continue;
                        pipe.EndWaitForConnection(pending);
                        var request = new byte[1];
                        var read = pipe.BeginRead(request, 0, 1, null, null);
                        if (WaitHandle.WaitAny(new[] { read.AsyncWaitHandle, stopping }, TimeSpan.FromSeconds(5)) != 0)
                            throw new IOException("Client did not send a request.");
                        if (pipe.EndRead(read) != 1 || request[0] != 1)
                            throw new InvalidDataException("Invalid client request.");
                        string sid = null;
                        pipe.RunAsClient(() => sid = WindowsIdentity.GetCurrent().User.Value);
                        uint pid;
                        if (!GetNamedPipeClientProcessId(pipe.SafePipeHandle, out pid))
                            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                        using (var client = Process.GetProcessById(checked((int)pid)))
                        {
                            if (!string.Equals(sid, config.UserSid, StringComparison.OrdinalIgnoreCase) || client.SessionId != config.SessionId || !WindowsSupport.IsSessionActive(config.SessionId))
                                throw new UnauthorizedAccessException("Client is not in the configured active user session.");
                        }
                        using (var writer = new StreamWriter(pipe) { AutoFlush = true })
                            writer.WriteLine(JsonConvert.SerializeObject(config));
                    }
                }
                catch (Exception ex)
                {
                    WindowsSupport.Log("Service: " + ex, EventLogEntryType.Error);
                    stopping.WaitOne(TimeSpan.FromSeconds(5));
                }
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint clientProcessId);
    }
}
