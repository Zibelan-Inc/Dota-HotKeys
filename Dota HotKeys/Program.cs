using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Dota_HotKeys.Class;

namespace Dota_HotKeys
{
    static class Program
    {
        private static string LogPath
        {
            get { return Path.Combine(AppSettings.DefaultFolder, "log.txt"); }
        }

        /// <summary>
        /// Punto de entrada principal para la aplicación.
        /// </summary>
        [STAThread]
        static void Main()
        {
            bool first;
            using (Mutex mutex = new Mutex(true, "Dota HotKeys", out first))
            {
                if (!first)
                {
                    // Dos a la vez se quitarian los atajos y el puerto la una a la otra.
                    MessageBox.Show(Txt.Get("Dota HotKeys ya está abierto. Míralo junto al reloj de Windows.",
                                            "Dota HotKeys is already running. Look next to the Windows clock."), "Dota HotKeys");
                    return;
                }
                AppLog.Open(LogPath);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) => Report(e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => Report(e.ExceptionObject as Exception);
                Application.Run(new frmMain());
            }
        }

        /// <summary>Un fallo suelto se apunta y se cuenta, pero no cierra el programa en plena partida.</summary>
        private static void Report(Exception ex)
        {
            if (ex == null)
                return;
            AppLog.Error(Txt.Get("fallo inesperado", "unexpected error"), ex);
            MessageBox.Show(ex.Message + Environment.NewLine + Environment.NewLine
                + Txt.Get("El detalle está en ", "Details in ") + LogPath,
                "Dota HotKeys", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
