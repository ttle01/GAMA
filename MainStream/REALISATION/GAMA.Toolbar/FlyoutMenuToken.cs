using GAMA.Client.Injection;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace GAMA.Toolbar
{
    public class FlyoutMenuToken : INotifyPropertyChanged
    {
        public string Key { get; }
        public string DisplayText { get; }
        public string ToolTip { get; private set; }
        private bool _isActive = true;
        public bool IsActive 
        {
            get => _isActive;
            protected set
            {
                if(_isActive != value)
                {
                    _isActive = value;
                    NotifyPropertyChanged();
                }
            }
        }

        public FlyoutMenuToken(string key, string displayText)
        {
            Key = key;
            DisplayText = displayText;
        }

        public virtual void RefreshIsActive(Dictionary<string, bool> authorizationByKey)
        {
            RefreshIsActive(Key, authorizationByKey);
        }

        protected void RefreshIsActive(string key, Dictionary<string, bool> authorizationByKey)
        {
            if (authorizationByKey.ContainsKey(key))
            {
                IsActive = authorizationByKey[key];
            }
            ToolTip = IsActive ? null : "Vous n'êtes pas autorisé à exécuter cette fonctionnalité.";
            NotifyPropertyChanged(nameof(ToolTip));
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void NotifyPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

    }

    public class FormFlyoutMenuToken : FlyoutMenuToken
    {
        public FormToken FormToken { get; }
        public FormFlyoutMenuToken(FormToken formToken) : base(formToken.FormName, formToken.FormDisplayName)
        {
            FormToken = formToken;
        }

        public override void RefreshIsActive(Dictionary<string, bool> authorizationByKey)
        {
            RefreshIsActive(FormToken.AuthorizationToken.GetKey(), authorizationByKey);
        }
    }
}
