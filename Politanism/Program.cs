using System;
using System.Windows.Forms;
using Politanism.Core;

namespace Politanism
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            StartupOptions options = StartupOptions.Parse(args);
            Application.Run(new MainForm(options));
        }
    }
}
