using System;
using System.Collections.Generic;
using System.Threading;
using log4net.Appender;
using log4net.Core;

namespace GAMA.Tracing.Appenders
{
    public class AsyncForwardingAppender : ForwardingAppender, IDisposable
    {
        private static readonly object EventsQueueLock = new object();
        private static int m_asyncLogFileAppenderCount;
        private Thread m_loggingThread;
        private readonly Queue<LoggingEvent> m_loggingQueue = new Queue<LoggingEvent>();
        private bool m_onClosing;
        private bool m_disposed;

        protected override void Append(LoggingEvent loggingEvent)
        {
            loggingEvent.Fix = FixFlags.ThreadName;

            lock (EventsQueueLock)
            {
                m_loggingQueue.Enqueue(loggingEvent);
            }
        }

        public AsyncForwardingAppender()
        {
            if (!m_onClosing)
            {
                m_loggingThread = new Thread(LogThreadMethod)
                {
                    IsBackground = true,
                    Name = "AsyncForwardingAppender-" + Interlocked.Increment(ref m_asyncLogFileAppenderCount),
                };
                m_loggingThread.Start();
            }
        }

        private void LogThreadMethod()
        {
            while (!m_onClosing && !m_disposed)
            {
                try
                {
                    bool isEmpty;

                    lock (EventsQueueLock)
                    {
                        isEmpty = (m_loggingQueue.Count == 0);
                    }

                    if (!isEmpty)
                    {
                        LoggingEvent le;

                        lock (EventsQueueLock)
                        {
                            le = m_loggingQueue.Dequeue();
                        }

                        if (m_onClosing)
                            break;

                        foreach (var appender in Appenders)
                        {
                            appender.DoAppend(le);
                        }
                    }
                    else
                    {
                        Thread.Sleep(10);
                    }
                }
                catch
                {

                }
            }
        }

        protected override void OnClose()
        {
            m_onClosing = true;

            base.OnClose();
        }

        ~AsyncForwardingAppender()
        {
            Dispose(false);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            try
            {
                if (!m_disposed) // Don't dispose more than once.
                {
                    // Mark the instance as disposed
                    m_disposed = true;

                    if (disposing)
                    {
                        if (m_loggingThread != null)
                        {
                            if (m_loggingThread.Join(500))
                            {
                                m_loggingThread.Abort();
                            }
                            m_loggingThread = null;
                        }
                    }
                }
            }
            catch
            {

            }
        }
    }
}
