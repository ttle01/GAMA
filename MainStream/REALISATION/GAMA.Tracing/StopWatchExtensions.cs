using System;
using System.Diagnostics;

namespace GAMA.Tracing
{
    public static class StopWatchExtensions
    {
        public static long ToMilliseconds(this Stopwatch stopWatch)
        {
            //Il y a un bug dans les propriété elpased du stopwatch qui donne de mauvaises valeur.
            //Par contre, la propriété ElapsedTicks donne la bonne valeur une fois converti
            //https://stackoverflow.com/questions/5113750/net-system-diagnostics-stopwatch-issue-returns-values-too-low

            var timeSpan = TimeSpan.FromTicks(stopWatch.ElapsedTicks);
            return Convert.ToInt64(timeSpan.TotalMilliseconds);
        }
    }
}
