using System;

namespace GAMA.Tracing.Controllers
{
    public class TraceItem
    {
        private string m_message;
        private string m_class;
        private string m_method;
        private string m_path;
        private int m_lineNumber;

        public string Message
        {
            get => m_message;
            set => m_message = value;
        }

        public string Class
        {
            get => m_class;
            set => m_class = value;
        }

        public string Method
        {
            get => m_method;
            set => m_method = value;
        }

        public string Path
        {
            get => m_path;
            set => m_path = value;
        }

        public int LineNumber
        {
            get => m_lineNumber;
            set => m_lineNumber = value;
        }

        public override string ToString()
        {
            return string.Join(Environment.NewLine, new string[] {
                $"{nameof(Class)}: {Class??"null"}",
                $"{nameof(Method)}: {Method??"null"}",
                $"{nameof(Message)}: {Message??"null"}",
                $"{nameof(LineNumber)}: {LineNumber}",
                $"{nameof(Path)}: {Path??"null"}"
            });
        }
    }
}
