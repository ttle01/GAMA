using GAMA.Client.Injection;
using GAMA.Tracing.Controllers;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace GAMA.Toolbar
{
    public class ConnectionStateViewModel : INotifyPropertyChanged
    {
        public Color? IconColor { get; private set; }
        public string ToolTipMessage { get; private set; }

        private Dictionary<string, bool> _authorizationByFormId = new Dictionary<string, bool>();
        public Dictionary<string, bool> AuthorizationByFormId
        {
            get => _authorizationByFormId;
            set => _authorizationByFormId = value ?? new Dictionary<string, bool>();
        }

        public void ChangeState(ConnectionStateItem connectionState)
        {
            AuthorizationByFormId = connectionState.AuthorizationByFormId;
            var tooltipMessage = connectionState.Message;
            IconColor = null;
            ToolTipMessage = null;

            switch (connectionState.ConnectionState)
            {
                case ConnectionState.Connected:
                    IconColor = (Color)ColorConverter.ConvertFromString(AppEntry.IconDarkGrey);
                    break;
                case ConnectionState.Disconnected:
                    Tracer.TraceInfo($"{connectionState.ConnectionState}");
                    break;
                case ConnectionState.Connecting:
                    IconColor = (Color)ColorConverter.ConvertFromString(AppEntry.IconMarineBlue);
                    tooltipMessage = $"En connection. {tooltipMessage}";
                    break;
                default:
                    Tracer.TraceWarning($"{connectionState.ConnectionState} n'est pas implémenté.{tooltipMessage}");
                    break;
            }

            ToolTipMessage = tooltipMessage;

            NotifyPropertyChanged(nameof(IconColor));
            NotifyPropertyChanged(nameof(ToolTipMessage));
        }


        public event PropertyChangedEventHandler PropertyChanged;
        private void NotifyPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

    }
}
