using System;
using System.Windows.Forms;
using HyperVBackup.UI;

namespace HyperVBackup
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
    }
}