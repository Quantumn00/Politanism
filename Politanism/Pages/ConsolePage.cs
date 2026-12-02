using System;
using System.Drawing;
using System.Windows.Forms;
using Politanism.Controls;
using Politanism.Core;

namespace Politanism.Pages
{
    /// <summary>Full-page console with a command line.</summary>
    public sealed class ConsolePage : UserControl
    {
        private readonly ConsoleView _view;

        public ConsolePage()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = ThemeManager.Current.WindowBg;
            Padding = new Padding(20, 16, 20, 18);

            _view = new ConsoleView();
            _view.Dock = DockStyle.Fill;
            _view.ShowPrompt = true;
            Controls.Add(_view);
        }

        public ConsoleView View
        {
            get { return _view; }
        }
    }
}
