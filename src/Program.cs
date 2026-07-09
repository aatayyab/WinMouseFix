using System;
using System.Threading;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        using var singleInstance = new Mutex(
            initiallyOwned: true,
            name: @"Local\WinMouseFix.SingleInstance",
            createdNew: out bool createdNew);

        if (!createdNew)
        {
            MessageBox.Show(
                "WinMouseFix is already running. Look for its mouse icon in the Windows notification area.",
                "WinMouseFix",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        using var context = new MouseFixApplicationContext();
        Application.Run(context);
    }
}
