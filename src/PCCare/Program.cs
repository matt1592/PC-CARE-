using System;
using System.Windows.Forms;

namespace PCCare
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == CpuTemperatureSession.ReaderArgument)
                return CpuTemperatureSession.RunReader(args);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }
    }
}
