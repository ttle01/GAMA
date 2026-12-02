using ALSTOM.INFRAICC.CommonServices.DiagnosticsSvc;
using log4net.Core;
using System;
using System.Diagnostics;

namespace GAMA.Tracing.Controllers
{
    public static class TraceHelper
    {
        public static TraceEntry GenerateTraceEntry(LoggingEvent loggingEvent)
        {
            TraceEventType logLevel = TraceEventType.Error;

            switch (loggingEvent.Level.Name)
            {
                case "WARN":
                    logLevel = TraceEventType.Warning;
                    break;
                case "INFO":
                    logLevel = TraceEventType.Information;
                    break;
                case "ERROR":
                    logLevel = TraceEventType.Error;
                    break;
                case "FATAL":
                    logLevel = TraceEventType.Critical;
                    break;
            }

            TraceEntry entry = new TraceEntry();

            TraceItem item = loggingEvent.MessageObject as TraceItem;

            if (item == null)
                return null;

            entry.EventType = logLevel;
            entry.Description = item?.Message;
            entry.Timestamp = DateTime.UtcNow;
            entry.MethodName = item?.Method;

            entry.LineNumber = item.LineNumber;

            entry.SourceFile = item?.Path;
            entry.ClassName = item?.Class;

            entry.MachineName = Environment.MachineName;
            entry.UserName = Environment.UserName;
            entry.ProcessName = Process.GetCurrentProcess().ProcessName;
            entry.UserDomainName = Environment.UserDomainName;

            return entry;
        }
    }
}
