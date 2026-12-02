using log4net;
using System;
using System.Data;
using System.Diagnostics;

namespace GAMA.Tracing.Controllers
{
    public static class Tracer
    {
        #region properties

        private static ILog _log;
        public static ILog Log4Net
        {
            get => _log;
            set => _log = value;
        }

        private static TraceLevel m_infraInfraTraceLevel;
        public static TraceLevel InfraTraceLevel
        {
            get => m_infraInfraTraceLevel;
            set => m_infraInfraTraceLevel = value;
        }

        #endregion

        #region Public Methods

        public static void TraceError(string messageFormat)
        {
            try
            {
                StackFrame frame = new StackFrame(1, true);
                var method = frame.GetMethod();
                var fileName = frame.GetFileName();
                var lineNumber = frame.GetFileLineNumber();

                _log?.Error(new TraceItem()
                {
                    Message = messageFormat,
                    Class = method.DeclaringType?.Name,
                    Method = method.Name,
                    LineNumber = lineNumber,
                    Path = fileName
                });

            }
            catch
            {
            }
        }

        public static void TraceWarning(string messageFormat)
        {
            try
            {
                StackFrame frame = new StackFrame(1, true);
                var method = frame.GetMethod();
                var fileName = frame.GetFileName();
                var lineNumber = frame.GetFileLineNumber();

                _log?.Warn(new TraceItem()
                {
                    Message = messageFormat,
                    Class = method.DeclaringType?.Name,
                    Method = method.Name,
                    LineNumber = lineNumber,
                    Path = fileName
                });

            }
            catch
            {
            }
        }

        public static void TraceInfoStart(params string[] messageParts)
        {
            TraceInfo(messageParts, 2, "Début");
        }

        public static void TraceInfoEnd(params string[] messageParts)
        {
            TraceInfo(messageParts, 2, "Fin");
        }

        public static void TraceInfo(params string[] messageParts)
        {
            TraceInfo(messageParts, 2);
        }

        public static void TraceInfo(string[] messageParts, int stackFrames = 1, string messagePrefix = null)
        {
            string message;

            if (messageParts != null && messageParts.Length > 0)
            {
                message = string.Join(", ", messageParts);
                message = messagePrefix != null ? $"{messagePrefix} - {message}" : message;
            }
            else
            { 
                message = messagePrefix??"--";
            }

            TraceInfo(message, stackFrames + 1);
        }

        public static void TraceInfo(string messageFormat, int stackFrames = 1)
        {
            try
            {
                StackFrame frame = new StackFrame(stackFrames, true);
                var method = frame.GetMethod();
                var fileName = frame.GetFileName();
                var lineNumber = frame.GetFileLineNumber();

                _log?.Info(new TraceItem()
                {
                    Message = messageFormat,
                    Class = method.DeclaringType?.Name,
                    Method = method.Name,
                    LineNumber = lineNumber,
                    Path = fileName
                });
            }
            catch
            {
            }
        }

        public static void TraceVerbose(string messageFormat)
        {
            try
            {
                StackFrame frame = new StackFrame(1, true);
                var method = frame.GetMethod();
                var fileName = frame.GetFileName();
                var lineNumber = frame.GetFileLineNumber();

                _log?.Info(new TraceItem()
                {
                    Message = messageFormat,
                    Class = method.DeclaringType?.Name,
                    Method = method.Name,
                    LineNumber = lineNumber,
                    Path = fileName
                });
            }
            catch
            {
            }
        }

        public static void TraceDebug(string messageFormat)
        {
            try
            {
                StackFrame frame = new StackFrame(1, true);
                var method = frame.GetMethod();
                var fileName = frame.GetFileName();
                var lineNumber = frame.GetFileLineNumber();

                _log?.Debug(new TraceItem()
                {
                    Message = messageFormat,
                    Class = method.DeclaringType?.Name,
                    Method = method.Name,
                    LineNumber = lineNumber,
                    Path = fileName
                });
            }
            catch
            {
            }
        }

        public static void TraceDuration(string monitoredActionName, Action actionToMonitor)
        {
            var stopWatch = new Stopwatch();
            TraceInfo($"Chronométrage - {monitoredActionName} - Début", 2);
            try
            {
                stopWatch.Start();
                actionToMonitor.Invoke();
            }
            finally
            {
                stopWatch.Stop();
                TraceInfo($"Chronométrage - {monitoredActionName} - Fin: {stopWatch.ToMilliseconds()} millisecondes", 2);
                stopWatch.Reset();
            }
        }

        public static T TraceInvoke<T>(Func<T> invoker, string traceExceptionMessage, bool isExceptionTracedOnly = true) where T : DataSet
        {
            T data = null;

            try
            {
                data = invoker.Invoke();
            }
            catch (Exception ex)
            {
                TraceError($"{traceExceptionMessage}{Environment.NewLine}{ex}");
                if (!isExceptionTracedOnly)
                {
                    throw;
                }
            };

            return data;
        }
        #endregion
    }
}