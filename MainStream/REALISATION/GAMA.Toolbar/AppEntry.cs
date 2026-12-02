using GAMA.Client.Injection;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Media;

namespace GAMA.Toolbar
{
    public class AppEntry : INotifyPropertyChanged
    {
        // les 3 couleurs du toolbar
        public const string IconMarineBlue = "#003399";
        public const string IconDarkGrey = "#555555";
        public const string IconMidLightGrey = "#A0A0A0";
        //public const string IconLightBlue = "#ADD8E6"; // Colors.LightBlue 

        private const string DisabledHex = IconMidLightGrey;
        public const string ExtraAppHex = IconDarkGrey;

        public int PriorityOrder => GetPriorityOrder();
        public double Opacity => GetOpacity();
        public string ToolTip => GetToolTipMessage();
        public Brush BackgroundBrush => GetBackgroundBrush();
        public string ShortcutPath { get; set; }
        public ConnectionStateViewModel ConnectionStateViewModel { get; } = new ConnectionStateViewModel();
        public int ProcessId { get; set; }
        public string Id { get; set; }
        public bool IsActive => !Dashboards.Any(d => d is FormFlyoutMenuToken) ||
                                Dashboards.Any(d => d is FormFlyoutMenuToken && d.IsActive);

        private bool _isNotifyPropertyChangedEnabled = true;
        public void BeginUpdate()
        {
            _isNotifyPropertyChangedEnabled = false;
        }

        public void EndUpdate()
        {
            _isNotifyPropertyChangedEnabled = true;
        }

        private string _hex;
        public string Hex 
        {
            get => _hex;
            set
            {
                _hex = value;
                NotifyVisualPropertiesChanged();
            }
        }
        public FlyoutMenuToken[] Dashboards { get; set; } = new FlyoutMenuToken[0];

        private bool _isDisabled = true;
        public bool IsDisabled
        {
            get => _isDisabled;
            set
            {
                _isDisabled = value;
                NotifyVisualPropertiesChanged();
            }
        }

        private int GetPriorityOrder()
        {
            var priorityOrder = 1;
            if (!string.IsNullOrWhiteSpace(ConnectionStateViewModel.ToolTipMessage)) { priorityOrder = 2; }
            if (IsDisabled) { priorityOrder = 3; }
            if (!IsActive) { priorityOrder = 4; }

            return priorityOrder;

        }

        private string GetToolTipMessage()
        {
            var messages = new List<string>();
            if (IsDisabled)
            {
                messages.Add($"{Id} indisponible.");
            }
            if (!IsActive)
            {
                messages.Add("Aucune fonctionnalité n'est disponible.");
            }
            if (!string.IsNullOrWhiteSpace(ConnectionStateViewModel.ToolTipMessage))
            {
                messages.Add(ConnectionStateViewModel.ToolTipMessage);
            }

            return messages.Count > 0 ? string.Join(Environment.NewLine, messages) : null;
        }

        public void ChangeState(ConnectionStateItem connectionState)
        {
            ConnectionStateViewModel.ChangeState(connectionState);
            foreach(var dashboard in Dashboards)
            {
                dashboard.RefreshIsActive(ConnectionStateViewModel.AuthorizationByFormId);
            }
            NotifyVisualPropertiesChanged();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void NotifyPropertyChanged([CallerMemberName] string propertyName = "")
        {
            if(_isNotifyPropertyChangedEnabled)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        private void NotifyVisualPropertiesChanged()
        {
            NotifyPropertyChanged(nameof(PriorityOrder));
            NotifyPropertyChanged(nameof(Opacity));
            NotifyPropertyChanged(nameof(Cursor));
            NotifyPropertyChanged(nameof(ToolTip));
            NotifyPropertyChanged(nameof(BackgroundBrush));
            NotifyPropertyChanged(nameof(IsActive));
        }
        private double GetOpacity()
        {
            return 1.0;
        }

        private Brush GetBackgroundBrush()
        {
            var disabledColor = (Color)ColorConverter.ConvertFromString(DisabledHex);
            var mainColor = (Color)ColorConverter.ConvertFromString(Hex ?? "#FFFFFF");  // ffffff = blanc
            var inactiveColor = (Color)ColorConverter.ConvertFromString(IconMidLightGrey); 

            var watermarkColor = GetWatermarkColor(mainColor, ConnectionStateViewModel.IconColor, disabledColor, inactiveColor);

            var backgroundColor = mainColor != watermarkColor ? watermarkColor : mainColor;
            return new SolidColorBrush(backgroundColor);
        }

        private Color GetWatermarkColor(Color mainColor, Color? connectionStateColor, Color disabledColor, Color inactiveColor)
        {
            if (IsDisabled) { return disabledColor; }
            if (!IsActive) { return inactiveColor; }
            if (connectionStateColor.HasValue) { return connectionStateColor.Value; }

            return mainColor;
        }
    }
}
