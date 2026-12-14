using System;
using System.IO;
using System.Windows.Forms;

namespace TestWindows
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Directory.SetCurrentDirectory(AppContext.BaseDirectory);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new testwindows());
        }
    }
}
