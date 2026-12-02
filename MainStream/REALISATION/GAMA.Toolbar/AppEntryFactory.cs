using GAMA.Tracing.Controllers;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GAMA.Toolbar
{
    public static class AppEntryFactory
    {
        private static Dictionary<string, AppEntry> _appEntryPerId = new()
        {
            { "FPA", new AppEntry { Id = "FPA", Hex = AppEntry.IconDarkGrey } },
            { "FPS", new AppEntry { Id = "FPS", Hex = AppEntry.IconDarkGrey } },
            { "GDC", new AppEntry { Id = "GDC", Hex = AppEntry.IconDarkGrey } },
            { "GDU", new AppEntry { Id = "GDU", Hex = AppEntry.IconDarkGrey } },
            { "GIC", new AppEntry { Id = "GIC", Hex = AppEntry.IconDarkGrey } },
            { "GSL", new AppEntry { Id = "GSL", Hex = AppEntry.IconDarkGrey } },
            { "GSV", new AppEntry { Id = "GSV", Hex = AppEntry.IconDarkGrey } },
            { "HAP", new AppEntry { Id = "HAP", Hex = AppEntry.IconDarkGrey } },
            { "IDO", new AppEntry { Id = "IDO", Hex = AppEntry.IconDarkGrey } },
            { "RHV", new AppEntry { Id = "RHV", Hex = AppEntry.IconDarkGrey } },
            { "RSMO", new AppEntry { Id = "RSMO", Hex = AppEntry.IconDarkGrey } },
            { "SIP", new AppEntry { Id = "SIP", Hex = AppEntry.IconDarkGrey } },
            { "SMR", new AppEntry { Id = "SMR", Hex = AppEntry.IconDarkGrey } },
            { "EVX", new AppEntry { Id = "EVX", Hex = AppEntry.IconDarkGrey } },			
            { "TAC", new AppEntry { Id = "TAC", Hex = AppEntry.IconDarkGrey } }
        };

        public static List<AppEntry> GetAll()
        {
            return _appEntryPerId.Values.ToList();
        }

        public static AppEntry Create(string id)
        {
            Tracer.TraceInfoStart($"{nameof(id)}:{id}");
            AppEntry entry = null;
            if (_appEntryPerId.TryGetValue(id, out entry))
            {
                entry = new AppEntry() { Id = entry.Id, Hex = entry.Hex };
            }
            else
            {
                entry = new AppEntry() { Id = id, Hex = AppEntry.ExtraAppHex };
            }

            Tracer.TraceInfoEnd($"{nameof(AppEntry.Id)}:{entry?.Id}");

            return entry;
        }
    }
}
