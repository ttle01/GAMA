using GAMA.Client.Injection;
using GAMA.Tracing.Controllers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace GAMA.Client
{
    public static class NotifyIconExtension
    {
        public static void RefreshAuthorization(this NotifyIcon notifyIcon)
        {
            Tracer.TraceInfoStart($"#{nameof(notifyIcon.ContextMenuStrip.Items)}: {notifyIcon.ContextMenuStrip.Items.Count}");

            foreach(var item in notifyIcon.ContextMenuStrip.Items)
            {
                (item as OpenFormToolStripMenuItem)?.RefreshAuthorization();          
            }

            Tracer.TraceInfoEnd();
        }

        public static void AddFormsToMenu(this NotifyIcon notifyIcon, IEnumerable<FormToken> formTokens, Action<FormToken> openForm, Func<FormToken, bool> checkAuthorization)
        {
            Tracer.TraceInfoStart();

            foreach (var formToken in formTokens.Reverse())
            {
                var display = string.IsNullOrWhiteSpace(formToken.FormDisplayName) ? formToken.FormName : formToken.FormDisplayName;
                Tracer.TraceInfo($"Ajout du menu {display}");
                var item = new OpenFormToolStripMenuItem(display, formToken.Image, (s, e) => { Item_Click(s, formToken, openForm, checkAuthorization); },
                                                         formToken, checkAuthorization);
                notifyIcon.ContextMenuStrip.Items.Insert(0, item);
            }

            Tracer.TraceInfoEnd();
        }

        private static void Item_Click(object sender, FormToken formToken, Action<FormToken> openForm, Func<FormToken, bool> checkAuthorization)
        {
            Tracer.TraceInfoStart($"{nameof(formToken)}:{formToken?.FormDisplayName}");

            var item = (ToolStripMenuItem)sender;
            var hasAuthorization = checkAuthorization(formToken);
            Tracer.TraceInfo();
            if (!hasAuthorization)
            {
                item.ToolTipText = $"Vous n'avez pas la permission d'ouvrir la forme {formToken.FormDisplayName}";
            }
            else
            {
                item.ToolTipText = null;
                openForm(formToken);
            }

            Tracer.TraceInfoEnd($"{nameof(hasAuthorization)}:{hasAuthorization}, {nameof(item.ToolTipText)}:{item.ToolTipText}");
        }
    }
}
