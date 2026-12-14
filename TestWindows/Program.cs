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
            using var editor = new testwindows();
            if (editor.ChooseInitialProject())
                Application.Run(editor);
        }
    }
}
