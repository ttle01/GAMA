using GAMA.Client.Injection;
using GAMA.Tracing.Controllers;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace GAMA.Client
{
    public class OpenFormToolStripMenuItem: ToolStripMenuItem
    {
        private readonly FormToken _formToken;
        private readonly Func<FormToken, bool> _checkPermission;
        public OpenFormToolStripMenuItem(string text, 
                                        Image image, 
                                        EventHandler onClick, 
                                        FormToken formToken, 
                                        Func<FormToken, bool> checkPermission)
            :base(text, image, onClick)
        {
            Tracer.TraceInfoStart();
            
            _formToken = formToken;
            _checkPermission = checkPermission;
            RefreshAuthorization();

            Tracer.TraceInfoEnd();
        }

        public void RefreshAuthorization()
        {
            Tracer.TraceInfoStart();

            Enabled = _checkPermission(_formToken);
            ToolTipText = Enabled ? null : $"Vous n'avez pas la permission d'ouvrir la forme {_formToken.FormDisplayName}";

            Tracer.TraceInfoEnd($"{nameof(Enabled)}:{Enabled}, {nameof(ToolTipText)}:{ToolTipText}");
        }
    }
}
