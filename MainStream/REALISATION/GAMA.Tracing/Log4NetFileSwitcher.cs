using System;
using System.IO;
using System.Linq;
using log4net;
using log4net.Appender;
using log4net.Repository.Hierarchy;

namespace GAMA.Tracing
{
    internal static class Log4NetFileSwitcher
    {
        /// <summary>
        /// Changes the file path of the RollingFileAppender at runtime.
        /// </summary>
        /// <param name="appenderName">The appender name in log4net config (e.g., "RollingLogFileAppender").</param>
        /// <param name="newDirectory">Directory to move the log to.</param>
        /// <param name="newFileName">Optional new file name; default keeps "GAMA_Client_Trace.log".</param>
        internal static void SwitchLogFile(string appenderName, string logFileName)
        {
            if(string.IsNullOrWhiteSpace(appenderName) || string.IsNullOrWhiteSpace(logFileName))
            {
                return;
            }

            var repo = (Hierarchy)LogManager.GetRepository();
            var app = repo.GetAppenders()
                          .OfType<RollingFileAppender>()
                          .FirstOrDefault(a => a.Name == appenderName);

            if (app == null)
            {
                throw new InvalidOperationException($"Appender '{appenderName}' not found.");
            }

            if (string.IsNullOrWhiteSpace(app.File))
            {
                throw new InvalidOperationException($"No File path.");
            }

            var filePath = Path.GetDirectoryName(app.File);

            var newFilePath = Path.Combine(filePath, logFileName);

            // Optional but recommended: non-exclusive locking to reduce contention
            app.LockingModel = new FileAppender.MinimalLock();

            // Changing the target file and reactivating options safely reopens the file
            lock (app)  // basic synchronization while we swap files
            {
                app.File = newFilePath;
                app.AppendToFile = true;   // keep appending in the new location
                app.ActivateOptions();     // closes old file handle, opens new one
            }

            // Optional: log a confirmation
            LogManager.GetLogger(typeof(Log4NetFileSwitcher))
                      .Info($"Log path changed to: {newFilePath}");
        }
    }
}
