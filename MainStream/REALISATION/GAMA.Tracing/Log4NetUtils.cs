using GAMA.Tracing.Controllers;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace GAMA.Tracing
{
    public static class Log4NetUtils
    {
        private static bool _log4NetStarted;

        public static void ConfigureLog4Net(string log4NetConfigurationFilePath, string moduleName)
        {
            try
            {
                if (!string.IsNullOrEmpty(log4NetConfigurationFilePath) && File.Exists(log4NetConfigurationFilePath))
                {

                    // If the log4net section is present in the configuration file, validate that an appender is configured by
                    // searching for appender nodes in the xml data.
                    var configFile = ConfigurationManager.OpenMappedExeConfiguration(new ExeConfigurationFileMap { ExeConfigFilename = log4NetConfigurationFilePath }, ConfigurationUserLevel.None);

                    log4net.Config.XmlConfigurator.ConfigureAndWatch(new FileInfo(configFile.FilePath));
                    Tracer.InfraTraceLevel = TraceLevel.Error;

                    // Notes from OIM.
                    // Hook up to the process exit event to make sure the log4net framework is shutdown properly.
                    // NOTE: ProcessExit is currently appropriate for both the server & client side.
                    //       If the client (Client Builder Extension) evolves to multiple application domains,
                    //          then it might be required in this case to hookup to the DomainUnload event.
                    AppDomain.CurrentDomain.ProcessExit += CurrentDomainProcessExit;

                    Tracer.Log4Net = log4net.LogManager.GetLogger(moduleName);

                    _log4NetStarted = true;
                }
            }
            catch (Exception ex)
            {
                Tracer.TraceError("Error creating the Log4Net tracer : {0}. " + ex);
            }
        }

        public static void ChangeConfiguredLog4NetFileName(string appenderName, string logFilePath)
        {
            var configFile = ConfigurationManager.OpenMappedExeConfiguration(new ExeConfigurationFileMap { ExeConfigFilename = Assembly.GetEntryAssembly().Location + ".config" }, ConfigurationUserLevel.None);
            var doc = new System.Xml.XmlDocument();
            doc.Load(configFile.FilePath);

            var fileParam = (System.Xml.XmlElement)doc.SelectSingleNode($"//log4net/appender[@name='{appenderName}']/param[@name='File']");
            var filePath = fileParam.GetAttribute("value");
            var folder = Path.GetDirectoryName(filePath);
            var newPath = System.IO.Path.Combine(folder, logFilePath);
            fileParam.SetAttribute("value", newPath);
            doc.Save(configFile.FilePath);
        }

        public static void SwitchLogFile(string appenderName, string logFilePath)
        {
            Log4NetFileSwitcher.SwitchLogFile(appenderName, logFilePath);
        }

        public static void InitializeLog4Net()
        {
            // Initialize the loggers and tracers of this service.
            Log4NetUtils.ConfigureLog4Net(Assembly.GetEntryAssembly().Location + ".config", Assembly.GetEntryAssembly().GetName().Name);
        }

        private static void CurrentDomainProcessExit(object sender, EventArgs e)
        {
            try
            {
                if (_log4NetStarted)
                {
                    // Make sure the cleanup of the log4net framework is done before exiting.
                    log4net.LogManager.Shutdown();
                }
            }
            catch { }
        }
    }
}
