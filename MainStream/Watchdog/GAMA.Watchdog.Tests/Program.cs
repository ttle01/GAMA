using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Security.Principal;
using System.Threading;
using Newtonsoft.Json;

namespace Gama.Watchdog.Tests
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "child")
            {
                File.WriteAllText(args[1], "started");
                Thread.Sleep(60000);
                return 0;
            }
            var root = Path.Combine(Path.GetTempPath(), "GamaWatchdogTest-" + Guid.NewGuid().ToString("N"));
            var processName = "GamaWatchdogTest_" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(root);
            try
            {
                var testExe = Assembly.GetExecutingAssembly().Location;
                var appExe = Path.Combine(root, processName + ".exe");
                File.Copy(testExe, appExe);
                foreach (var dll in Directory.GetFiles(Path.GetDirectoryName(testExe), "*.dll"))
                    File.Copy(dll, Path.Combine(root, Path.GetFileName(dll)));
                var settings = Path.Combine(root, "appsettings.json");
                var marker = Path.Combine(root, "started.txt");
                var config = new WatchdogConfiguration
                {
                    ApplicationsRoot = root, MaintenanceRoot = root,
                    UserSid = WindowsIdentity.GetCurrent().User.Value,
                    SessionId = Process.GetCurrentProcess().SessionId, PollSeconds = 2,
                    Applications = new System.Collections.Generic.List<ApplicationConfiguration> {
                        new ApplicationConfiguration { Id = "test_" + Guid.NewGuid().ToString("N"), Executable = Path.GetFileName(appExe), Settings = "appsettings.json", Arguments = "child \"" + marker + "\"" }
                    }
                };
                config.Validate();
                var app = config.Applications[0];
                var check = Assembly.Load("GAMA.Watchdog.Agent").GetType("Gama.Watchdog.Agent.Program", true).GetMethod("Check", BindingFlags.Static | BindingFlags.NonPublic);
                Action runCheck = () => check.Invoke(null, new object[] { config, app, config.SessionId });

                File.WriteAllText(settings, "{\"Autostart\":false}");
                runCheck();
                Assert(!File.Exists(marker), "disabled application started");
                File.WriteAllText(settings, "{\"Autostart\":\"false\"}");
                AssertThrows<InvalidDataException>(() => Policy.AutostartEnabled(settings));
                File.WriteAllText(settings, "{}");
                Assert(Policy.AutostartEnabled(settings), "missing Autostart should be enabled");
                AssertThrows<InvalidDataException>(() => config.Resolve("..\\outside.exe"));
                Assert(!WatchdogConfiguration.IsAbsolutePath(@"C:relative") && !WatchdogConfiguration.IsAbsolutePath(@"\relative"), "drive-relative path accepted");
                AssertThrows<FileNotFoundException>(() => Policy.IsMaintenanceLocked(Path.Combine(root, "missing"), Path.Combine(root, "missing", "x.lock")));

                var configPath = Path.Combine(root, "watchdog.json");
                File.WriteAllText(configPath, JsonConvert.SerializeObject(config));
                CheckServicePipe(configPath, config, true);
                var originalSession = config.SessionId;
                config.SessionId = originalSession + 10000;
                File.WriteAllText(configPath, JsonConvert.SerializeObject(config));
                CheckServicePipe(configPath, config, false);
                config.SessionId = originalSession;
                File.WriteAllText(configPath, JsonConvert.SerializeObject(config));
                var maintenance = Path.Combine(Path.GetDirectoryName(testExe), "GAMA.Watchdog.Maintenance.exe");
                var operation = Guid.NewGuid().ToString("D");
                using (var gate = WindowsSupport.CreateGate(app.Id, config.UserSid))
                {
                    Assert(WindowsSupport.Enter(gate, 1000), "could not acquire gate");
                    using (var begin = StartMaintenance(maintenance, "begin", configPath, app.Id, operation))
                    {
                        Thread.Sleep(500);
                        Assert(!begin.HasExited, "maintenance did not wait for launch gate");
                        Assert(!File.Exists(config.LockPath(app)), "lock appeared before gate was released");
                        gate.ReleaseMutex();
                        Assert(begin.WaitForExit(10000) && begin.ExitCode == 0, "begin failed");
                    }
                }
                Assert(File.Exists(config.LockPath(app)), "begin did not create lock");
                runCheck();
                Assert(!File.Exists(marker), "locked application started");
                using (var wrongEnd = StartMaintenance(maintenance, "end", configPath, app.Id, Guid.NewGuid().ToString("D")))
                    Assert(wrongEnd.WaitForExit(10000) && wrongEnd.ExitCode != 0 && File.Exists(config.LockPath(app)), "wrong owner cleared lock");
                using (var end = StartMaintenance(maintenance, "end", configPath, app.Id, operation))
                    Assert(end.WaitForExit(10000) && end.ExitCode == 0, "end failed");
                runCheck();
                Assert(SpinWait.SpinUntil(() => File.Exists(marker), 10000), "enabled application did not start");
                var processes = Process.GetProcessesByName(processName);
                Assert(processes.Length == 1, "expected one child");
                foreach (var process in processes) process.Dispose();
                runCheck();
                processes = Process.GetProcessesByName(processName);
                Assert(processes.Length == 1, "running application was started again");
                foreach (var process in processes) process.Dispose();
                Console.WriteLine("Watchdog policy, launch and maintenance coordination checks passed.");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
            finally
            {
                foreach (var process in Process.GetProcessesByName(processName))
                    using (process) { if (!process.HasExited) { process.Kill(); process.WaitForExit(); } }
                Directory.Delete(root, true);
            }
        }

        private static Process StartMaintenance(string exe, string action, string config, string id, string operation)
        {
            return Process.Start(new ProcessStartInfo(exe, action + " \"" + config + "\" " + id + " " + operation) { UseShellExecute = false, CreateNoWindow = true });
        }
        private static void CheckServicePipe(string path, WatchdogConfiguration config, bool authorized)
        {
            var name = "GamaWatchdogTest_" + Guid.NewGuid().ToString("N");
            var type = Assembly.Load("GAMA.Watchdog.Service").GetType("Gama.Watchdog.Service.WatchdogService", true);
            var service = Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { path, name }, null);
            var stop = (ManualResetEvent)type.GetField("stopping", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(service);
            var run = type.GetMethod("Run", BindingFlags.Instance | BindingFlags.NonPublic);
            var thread = new Thread(() => run.Invoke(service, null)) { IsBackground = true };
            thread.Start();
            try
            {
                using (var pipe = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.None, TokenImpersonationLevel.Impersonation))
                {
                    pipe.Connect(10000);
                    pipe.WriteByte(1);
                    pipe.Flush();
                    using (var reader = new StreamReader(pipe))
                    {
                        var line = reader.ReadLine();
                        if (!authorized) Assert(line == null, "service accepted a client in the wrong session");
                        else
                        {
                            var response = JsonConvert.DeserializeObject<WatchdogConfiguration>(line);
                            Assert(response != null && response.SessionId == config.SessionId && response.UserSid == config.UserSid, "service authorization or response failed");
                        }
                    }
                }
            }
            finally { stop.Set(); Assert(thread.Join(10000), "service worker did not stop"); stop.Dispose(); }
        }
        private static void Assert(bool condition, string message) { if (!condition) throw new Exception(message); }
        private static void AssertThrows<T>(Action action) where T : Exception
        {
            try { action(); } catch (T) { return; }
            throw new Exception("Expected " + typeof(T).Name);
        }
    }
}
