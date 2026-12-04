using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Gama.Watchdog
{
    public static class WindowsSupport
    {
        public const string PipeName = "GAMA.Watchdog.v1";

        public static Mutex CreateGate(string id, string userSid)
        {
            var security = new MutexSecurity();
            security.SetAccessRuleProtection(true, false);
            security.AddAccessRule(new MutexAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), MutexRights.FullControl, AccessControlType.Allow));
            security.AddAccessRule(new MutexAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), MutexRights.FullControl, AccessControlType.Allow));
            security.AddAccessRule(new MutexAccessRule(new SecurityIdentifier(userSid), MutexRights.Synchronize | MutexRights.Modify, AccessControlType.Allow));
            bool created;
            return new Mutex(false, @"Global\GAMA.Watchdog." + id.ToUpperInvariant(), out created, security);
        }

        public static bool Enter(Mutex mutex, int milliseconds)
        {
            try { return mutex.WaitOne(milliseconds); }
            catch (AbandonedMutexException) { return true; }
        }

        public static void Log(string message, EventLogEntryType type)
        {
            try { EventLog.WriteEntry("Application", "GAMA Watchdog: " + message, type); }
            catch (Exception ex) { Console.Error.WriteLine(message + " (event log: " + ex.Message + ")"); }
        }

        public static bool IsSessionActive(int sessionId)
        {
            IntPtr buffer;
            int bytes;
            if (!WTSQuerySessionInformation(IntPtr.Zero, sessionId, 8, out buffer, out bytes))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                if (bytes < sizeof(int)) throw new InvalidDataException("Invalid session state.");
                return Marshal.ReadInt32(buffer) == 0;
            }
            finally { WTSFreeMemory(buffer); }
        }

        public static void VerifyServicePipe(NamedPipeClientStream pipe)
        {
            uint pipePid;
            if (!GetNamedPipeServerProcessId(pipe.SafePipeHandle, out pipePid))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            var manager = OpenSCManager(null, null, 1);
            if (manager == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                var service = OpenService(manager, "GamaWatchdog", 4);
                if (service == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                try
                {
                    ServiceStatusProcess status;
                    int needed;
                    if (!QueryServiceStatusEx(service, 0, out status, Marshal.SizeOf(typeof(ServiceStatusProcess)), out needed))
                        throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                    if (status.CurrentState != 4 || status.ProcessId == 0 || status.ProcessId != pipePid)
                        throw new UnauthorizedAccessException("Pipe server is not the running GamaWatchdog service.");
                }
                finally { CloseServiceHandle(service); }
            }
            finally { CloseServiceHandle(manager); }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ServiceStatusProcess
        {
            public uint ServiceType, CurrentState, ControlsAccepted, Win32ExitCode, ServiceSpecificExitCode;
            public uint CheckPoint, WaitHint, ProcessId, ServiceFlags;
        }
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint serverProcessId);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr OpenSCManager(string machine, string database, uint access);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr OpenService(IntPtr manager, string name, uint access);
        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool QueryServiceStatusEx(IntPtr service, int level, out ServiceStatusProcess status, int size, out int needed);
        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool CloseServiceHandle(IntPtr handle);

        [DllImport("wtsapi32.dll", SetLastError = true)]
        private static extern bool WTSQuerySessionInformation(IntPtr server, int sessionId, int infoClass, out IntPtr buffer, out int bytes);
        [DllImport("wtsapi32.dll")]
        private static extern void WTSFreeMemory(IntPtr memory);
    }
}
