using GAMA.Client.Injection;
using GAMA.Tracing.Controllers;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace GAMA.Client
{
    public class NotifyIconBuilder
    {
        public NotifyIcon Build(Icon icon, string name, IEnumerable<FormToken> formTokens, Action<FormToken> openForm, Action shutdown)
        {
            Tracer.TraceInfoStart();

            var notifyIcon = new System.Windows.Forms.NotifyIcon()
            {
                Icon = icon,
                Text = name,
                Visible = true
            };

            notifyIcon.ContextMenuStrip = new System.Windows.Forms.ContextMenuStrip();

            Tracer.TraceInfo($"Ajout du menu Quitter.");
            notifyIcon.ContextMenuStrip.Items.Add("Quitter", null, (s, e) => { shutdown(); });

            Tracer.TraceInfoEnd();

            return notifyIcon;
        }

    }
}
