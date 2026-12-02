using System;
using System.IO;
using GAMA.Tracing.Controllers;
using log4net.Core;
using log4net.Layout.Pattern;

namespace GAMA.Tracing.Patterns
{
    public class TraceItemPatternLayout : PatternLayoutConverter
    {
        protected override void Convert(TextWriter writer, LoggingEvent loggingEvent)
        {
            TraceItem item = loggingEvent.MessageObject as TraceItem;

            if (item != null)
            {
                string logToRender = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss:ffff") + " " + loggingEvent.Level +
                                     " [" + item?.Class + "] " + "[" + item?.Method + "] " + item?.Message +
                                     Environment.NewLine + Environment.NewLine;

                writer.Write(logToRender);
            }
        }
    }
}
