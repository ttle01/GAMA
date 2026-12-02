using System;
using System.Collections;
using System.Data;
using System.Linq;

namespace GAMA.Tracing.Controllers
{
    public static class TracerMessageValueExtensions
    {
        private const string NullValue = "null";
        public static string ToTraceFormat(this DateTime? date, string descriptor)
        {
            string message;

            if (date.HasValue)
            {
                message = date.Value.ToTraceFormat(descriptor);
            }
            else
            {
                message = $"{descriptor}: {NullValue}";
            }

            return message;
        }

        public static string ToTraceFormat(this DateTime date, string descriptor)
        {
            return $"{descriptor}: {date.ToString("yyyy-MM-dd HH:mm:ss")}";
        }

        public static string ToTraceFormat(this string value, string descriptor)
        {
            return ((object)value).ToTraceFormat(descriptor);
        }

        public static string ToTraceFormat(this object value, string descriptor)
        {
            string message;

            if (!(value is string) && value is IEnumerable)
            {
                message = ((IEnumerable)value).Cast<object>().ToTraceFormat(descriptor);
            }
            else
            {
                message = $"{descriptor}: {value?.ToString() ?? NullValue}";
            }

            return message;
        }

        public static string ToTraceFormat(this DataSet value, string descriptor)
        {
            string message;

            if (value == null)
            {
                message = $"{descriptor}: {NullValue}";
            }
            else
            {
                var tableIndexPairs = value.Tables.Cast<DataTable>()
                                            .Select((t, i) => new { Table = t, Index = i })
                                            .Where(ti => ti.Table.Rows.Count > 0);

                var messages = from pair in tableIndexPairs
                                let tableName = string.IsNullOrEmpty(pair.Table.TableName) ? pair.Index.ToString() : pair.Table.TableName
                                let rowMessage = $"{tableName}.{pair.Table.Rows.ToTraceFormat(nameof(DataTable.Rows))}"
                                select rowMessage;

                message = $"{descriptor}: {string.Join(", ", messages.ToArray())}";
            }

            return message;
        }

        public static string ToTraceFormat(this IEnumerable values, string descriptor)
        {
            string message;

            if (values == null)
            {
                message = $"{descriptor}: {NullValue}";
            }
            else if(values is string)
            {
                message = ((object)values).ToTraceFormat(descriptor);
            }
            else 
            {
                message = $"#{descriptor}: {values.Cast<object>().Count()}";
            }

            return message;
        }
    }
}
