using ALSTOM.INFRAICC.CommonServices.Logging.Client.Blocks;
using ALSTOM.INFRAICC.CommonServices.Logging.Shared.Entities;
using System;
using System.Reflection;

namespace GAMA.Tracing.Controllers
{
    public sealed class Logger
    {
        public static Logger Instance { get; } = new Logger();

        private Logger()
        {

        }
        public IBlockLogging LoggingBlock { get; set; }

        private bool ProcessApplicationLog(ApplicationLog log)
        {
            var processed = false;

            if (log != null)
            {
                switch (log.Type)
                {
                    case ApplicationLogType.ApplicationException:
                        LoggingBlock?.WriteApplicationExceptionToApplicationLog(log.EventTimeStamp, log.ApplicationName, log.AdmistratorFriendlyMessage);
                        break;
                    case ApplicationLogType.ApplicationStart:
                        LoggingBlock?.WriteApplicationStartedToApplicationLog(log.EventTimeStamp, log.ApplicationName);
                        break;
                    case ApplicationLogType.ApplicationStop:
                        LoggingBlock?.WriteApplicationStartedToApplicationLog(log.EventTimeStamp, log.ApplicationName);
                        break;
                }

                processed = true;
            }

            return processed;
        }

        private bool ProcessOperationalLog(OperationalLog log)
        {
            var processed = false;

            if (log != null)
            {
                OperationalLogEntry operationalLogEntry = new OperationalLogEntry();
                operationalLogEntry.EntryId = log.EntryId;
                operationalLogEntry.EntryType = log.EntryType;
                operationalLogEntry.EventTimeStamp = DateTime.UtcNow;
                operationalLogEntry.MachineName = log.MachineName;
                operationalLogEntry.OperationType = log.OperationType;
                operationalLogEntry.ProfileId = log.ProfileId;
                operationalLogEntry.UserId = log.UserId;
                operationalLogEntry.Location = log.Location;
                operationalLogEntry.ItemId = "GIC";

                string synopsys = log.CreateLogSynopsys();
                if (!string.IsNullOrEmpty(synopsys))
                {
                    operationalLogEntry.Synopsys = synopsys.Length <= 1000 ? synopsys : synopsys.Substring(0, 1000);
                }

                operationalLogEntry.UserId = log.UserId;

                LogExtension logExtension = log.CreateLogExtension();
                if (logExtension != null)
                {
                    operationalLogEntry.Extension = logExtension.Serialize();
                }

                LoggingBlock?.WriteOperationalLog(operationalLogEntry);

                processed = true;
            }

            return processed;
        }

        /// <summary>
        /// Logs the timestamp of an application start / stop.
        /// </summary>
        /// <param name="timeStamp">The timestamp of the application log.</param>
        /// <param name="applicationName">The name of the application associated with the log.</param>
        /// <param name="start">Flag indicating whether this is an application start (true) or stop (false).</param>
        public void LogApplicationStartStop(string applicationName, bool start, DateTime timeStamp)
        {
            ProcessApplicationLog(new ApplicationLog(timeStamp)
            {
                Type = start ? ApplicationLogType.ApplicationStart : ApplicationLogType.ApplicationStop,
                ApplicationName = applicationName
            });
        }

        /// <summary>
        /// Logs the timestamp of an application start / stop. The log will be timestamped as of right now.
        /// </summary>
        /// <param name="applicationName">The name of the application associated with the log.</param>
        /// <param name="start">Flag indicating whether this is an application start (true) or stop (false).</param>
        public void LogApplicationStartStop(string applicationName, bool start)
        {
            LogApplicationStartStop(applicationName, start, DateTime.UtcNow);
        }

        /// <summary>
        /// Logs an application level message to the system's application logs (Infra ICC). The application level messages must
        /// be user friendly and address high level issues or state changes such as connection level to third party applications,
        /// user level interpretations of application level exceptions, etc. The log will be timestamped as of right now.
        /// </summary>
        /// <param name="applicationName">The name of the application associated with the log.</param>
        /// <param name="administratorFriendlyMessage">The administrator user friendly message to log.</param>
        public void LogApplicationMessage(string applicationName, string administratorFriendlyMessage)
        {
            LogApplicationMessage(applicationName, administratorFriendlyMessage, DateTime.UtcNow);
        }

        /// <summary>
        /// Logs an application level message to the system's application logs (Infra ICC). The application level messages must
        /// be user friendly and address high level issues or state changes such as connection level to third party applications,
        /// user level interpretations of application level exceptions, etc.
        /// </summary>
        /// <param name="timeStamp">The timestamp of the application log.</param>
        /// <param name="applicationName">The name of the application associated with the log.</param>
        /// <param name="administratorFriendlyMessage">The administrator user friendly message to log.</param>
        public void LogApplicationMessage(string applicationName, string administratorFriendlyMessage, DateTime timeStamp)
        {
            ProcessApplicationLog(new ApplicationLog(timeStamp)
            {
                Type = ApplicationLogType.ApplicationException,
                ApplicationName = applicationName,
                AdmistratorFriendlyMessage = administratorFriendlyMessage
            });
        }

        /// <summary>
        /// Logs an application level message to the system's application logs (Infra ICC). The application level messages must
        /// be user friendly and address high level issues or state changes such as connection level to third party applications,
        /// user level interpretations of application level exceptions, etc. The log will be timestamped as of right now.
        /// </summary>
        /// <param name="administratorFriendlyMessage">The administrator user friendly message to log.</param>
        public void LogApplicationMessage(string administratorFriendlyMessage)
        {
            LogApplicationMessage(administratorFriendlyMessage, DateTime.UtcNow);
        }

        /// <summary>
        /// Logs an application level message to the system's application logs (Infra ICC). The application level messages must
        /// be user friendly and address high level issues or state changes such as connection level to third party applications,
        /// user level interpretations of application level exceptions, etc.
        /// </summary>
        /// <param name="timeStamp">The timestamp of the application log.</param>
        /// <param name="administratorFriendlyMessage">The administrator user friendly message to log.</param>
        public void LogApplicationMessage(string administratorFriendlyMessage, DateTime timeStamp)
        {
            LogApplicationMessage(Assembly.GetCallingAssembly().GetName().Name, administratorFriendlyMessage, timeStamp);
        }

        /// <summary>
        /// Logs an operational log message to the system's operationlal logs (Infra ICC). The operational log must be fully
        /// constructed before being sent to this method, including the timestamp.
        /// </summary>
        /// <param name="log">The operational log to log.</param>
        public void LogOperationalLog(OperationalLog log)
        {
            ProcessOperationalLog(log);
        }
    }
}
