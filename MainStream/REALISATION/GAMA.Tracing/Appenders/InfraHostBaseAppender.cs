using GAMA.Tracing.Controllers;
using log4net.Appender;
using log4net.Core;

namespace GAMA.Tracing.Appenders
{
    public class InfraHostBaseAppender : AppenderSkeleton
    {
        protected override void Append(LoggingEvent loggingEvent)
        {
            IICCComposedHostBaseUtilities.BlockDatabaseTrace?.WriteTrace(TraceHelper.GenerateTraceEntry(loggingEvent));
        }
    }
}
