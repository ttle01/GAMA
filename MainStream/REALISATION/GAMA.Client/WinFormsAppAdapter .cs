using GAMA.Client.Injection;
using System;
using System.Windows.Forms;

namespace GAMA.Client
{
    public class WinFormsAppAdapter : IWinFormsApp
    {
        public event EventHandler Idle
        {
            add { Application.Idle += value; }
            remove { Application.Idle -= value; }
        }

        public void Exit() => Application.Exit();
    }

}
