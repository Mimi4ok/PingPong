using System;
using System.Windows.Forms;

namespace PingPongOnline
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Запускаємо твою Form1
            Application.Run(new Form1());
        }
    }
}